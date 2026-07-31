// ClsRoleAccessControl.cs
//
// Single source of truth for "can the current user see or use this module".
// Every show/hide decision driven by Manage Roles -> Role Type -> module
// permissions (Create/Read/Update/Delete) lives here. Screens and navigation
// code call into this class and never re-implement the logic themselves.
//
// Design notes:
//   - Admins (UserSession.UserType == 4) always get full access — same
//     invariant the rest of the app already relies on.
//   - If the current user has NOT been assigned a RoleType yet (the new
//     user_role_assignment table has no row for them), this class falls back
//     to the *existing* legacy visibility rules (the isAdmin/hasServer checks
//     that used to live in MainWindow.ApplyRoleVisibility) so nothing changes
//     for anyone until an admin opts a user into the new Role Type system.
//   - Once a RoleType is assigned, that role's saved Create/Read/Update/Delete
//     flags are authoritative for that module (defaulting to all-off until an
//     admin turns them on in Manage Roles — standard RBAC behaviour).
//
// Usage:
//   ClsRoleAccessControl.Refresh();                         // call once after login
//   ClsRoleAccessControl.CanRead("SearchVideo");             // module visible?
//   ClsRoleAccessControl.CanCreate("SearchReserveVideo");     // "Add Evidence" allowed?
//   ClsRoleAccessControl.ApplyNavigationVisibility(accessSubMenu, deviceSubMenu, settingsSubMenu);
//   ClsRoleAccessControl.ApplyTileVisibility(accessTilesPanel, deviceTilesPanel, settingsTilesPanel);
//   ClsRoleAccessControl.ApplyActionVisibility(btnDelete, "SearchReserveVideo", RoleAction.Delete);

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Views;

namespace AegentVMS.WPF.Common
{
    public enum RoleAction { Create, Read, Update, Delete }

    public static class ClsRoleAccessControl
    {
        private static readonly object _lock = new object();

        // Cache is keyed by UserID so switching users (re-login) reloads it.
        private static int _loadedForUserId = int.MinValue;
        private static bool _isAdmin;
        private static bool _hasRoleAssigned;

        /// <summary>True when one of the signed-in user's assigned Role Types is the
        /// administrator role (<see cref="AdminRoleName"/>).</summary>
        private static bool _holdsAdminRole;
        private static Dictionary<string, ModulePermissionRow> _permissionsByModuleKey =
            new Dictionary<string, ModulePermissionRow>(StringComparer.OrdinalIgnoreCase);

        // Display order configured in Add/Edit Module (module.SortOrder), keyed by ModuleKey.
        // Drives the order of the sidebar nav items and the Home tiles.
        private static Dictionary<string, int> _sortOrderByModuleKey =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Raised after <see cref="Refresh"/> rebuilds the cache, so screens already on
        /// display (sidebar, Home) can re-apply visibility without a re-login.
        /// </summary>
        public static event Action PermissionsChanged;

        // Even when a role hides everything else, an administrator keeps Manage Roles —
        // otherwise saving a role that removes it would lock every admin out of the only
        // screen that could undo the change.
        private static readonly HashSet<string> AdminSafetyNetModules =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "ManageRoles"
            };

        /// <summary>
        /// Modules every signed-in user can always OPEN, whatever their role's Read flag says.
        ///
        /// Manage Roles is reachable by design: the screen filters itself, so a non-admin only
        /// ever sees the roles they are allowed to (the "Admin" role is never listed for them).
        /// Read alone opens it read-only — what a user may actually change there still follows
        /// that role's Create/Update/Delete flags, so this grants visibility, never authority.
        /// </summary>
        private static readonly HashSet<string> AlwaysReadableModules =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                //"ManageRoles"
            };

        /// <summary>Both administrator user types (3 and 4), as the rest of the app treats them.
        /// Broader than <see cref="IsAdmin"/> — used only for the Manage Roles safety net so a
        /// UserType 3 admin cannot be locked out either.</summary>
        private static bool IsAdministratorAccount =>
            UserSession.UserType == 3 || UserSession.UserType == 4;

        // ── Administrator role type ──────────────────────────────────────────
        // The "Admin" Role Type is the one that can hand out every permission in
        // the system, so only administrators may see or edit it. Everyone else
        // gets a Role Type list with it filtered out (Manage Roles, and the role
        // assignment lists on User Registration / Edit User).

        /// <summary>Name of the built-in administrator Role Type.</summary>
        public const string AdminRoleName = "Admin";

        /// <summary>True when the given Role Type name is the administrator role.</summary>
        public static bool IsAdminRoleName(string roleTypeName) =>
            string.Equals((roleTypeName ?? string.Empty).Trim(), AdminRoleName, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// True when the signed-in user is an administrator — the only users allowed to
        /// view or manage the Admin role and its permissions.
        ///
        /// The assigned Role Type is authoritative: an account holding "Supervisor" is a
        /// supervisor even if its UserType says 4. Only while a user has no Role Type
        /// assigned at all does this fall back to the legacy account-type check, so the
        /// first administrator — set up before anyone has been given a role — doesn't
        /// lose the Admin row from Manage Roles and become unable to grant it.
        /// </summary>
        public static bool IsAdministrator
        {
            get
            {
                EnsureLoaded();
                return _hasRoleAssigned ? _holdsAdminRole : IsAdministratorAccount;
            }
        }

        /// <summary>
        /// Returns the Role Types the signed-in user is allowed to see: everything for
        /// an administrator, everything except the "Admin" role for anyone else.
        /// Always returns a new list, so callers can mutate the result freely.
        /// </summary>
        public static List<ComboItem> FilterRoleTypesForCurrentUser(IEnumerable<ComboItem> roleTypes)
        {
            var list = (roleTypes ?? Enumerable.Empty<ComboItem>())
                       .Where(r => r != null)
                       .ToList();

            if (IsAdministrator) return list;

            return list.Where(r => !IsAdminRoleName(r.Name)).ToList();
        }

        /// <summary>Guard for anything that loads or writes a single Role Type: a non-admin
        /// must never reach the Admin role, even if a stale selection or an id from another
        /// screen points at it.</summary>
        public static bool CanAccessRoleType(string roleTypeName) =>
            IsAdministrator || !IsAdminRoleName(roleTypeName);

        // ── Legacy fallback map (mirrors the old MainWindow.ApplyRoleVisibility) ──
        // Used ONLY when the current user has no RoleType assigned yet.

        private static readonly HashSet<string> AlwaysVisibleModules =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "ImportVideos", "SearchVideo", "SearchReserveVideo", "SearchLog", "ReviewVideo"
            };

        private static readonly HashSet<string> AdminOnlyModules =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "CustomerDetails"
            };

        private static readonly HashSet<string> AdminAndServerRequiredModules =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "DeviceRegistration", "SearchDevice", "SearchDeviceList", "LiveDetails",
                "SearchUser", "UserRegistration", "MapUserAccess", "ManageRoles",
                "Settings", "CustomFields", "P3000Setup", "GenerateDeviceList"
            };

        // ── Load / cache ─────────────────────────────────────────────────────

        /// <summary>Reloads the current user's role + module permissions. Call once after login
        /// (and again if you change a user's Role Type mid-session and need it to take effect now).</summary>
        public static void Refresh()
        {
            lock (_lock)
            {
                _permissionsByModuleKey = new Dictionary<string, ModulePermissionRow>(StringComparer.OrdinalIgnoreCase);
                _sortOrderByModuleKey   = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                _isAdmin          = UserSession.UserType == 4;
                _hasRoleAssigned  = false;
                _holdsAdminRole   = false;
                _loadedForUserId  = UserSession.UserID;

                try
                {
                    var biz = new AegentBusinessAccess(
                        UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                    // Module catalogue — only used for display order (Add/Edit Module -> Sort Order).
                    try
                    {
                        foreach (var module in biz.GetModules() ?? new List<ModuleItem>())
                            if (!string.IsNullOrWhiteSpace(module.ModuleKey))
                                _sortOrderByModuleKey[module.ModuleKey] = module.SortOrder;
                    }
                    catch (Exception exOrder)
                    {
                        // Ordering is cosmetic — fall back to the order declared in XAML.
                        System.Diagnostics.Debug.WriteLine("ClsRoleAccessControl sort order load: " + exOrder.Message);
                    }

                    // Assigned roles are authoritative for everyone, administrators included:
                    // what Manage Roles says a role can read is what that role sees. Admins only
                    // fall back to "full access" while they have no role assigned at all.
                    var roleTypeIds = biz.GetUserRoles(UserSession.UserID) ?? new List<int>();

                    // Does the user hold the "Admin" Role Type? Decided here (once per
                    // login) so IsAdministrator never has to hit the database again.
                    try
                    {
                        var allRoleTypes = biz.GetRoleTypes(UserSession.CustomerID) ?? new List<ComboItem>();
                        _holdsAdminRole = allRoleTypes.Any(
                            rt => rt != null && roleTypeIds.Contains(rt.Id) && IsAdminRoleName(rt.Name));
                    }
                    catch (Exception exRoles)
                    {
                        // Can't tell -> stay with the account-type answer alone. Failing
                        // "not an admin role" only ever hides the Admin role, never exposes it.
                        _holdsAdminRole = false;
                        System.Diagnostics.Debug.WriteLine("ClsRoleAccessControl admin role check: " + exRoles.Message);
                    }

                    if (roleTypeIds.Count == 0) return; // no roles assigned -> legacy fallback applies

                    // A user can now hold several roles at once — union their permissions,
                    // module by module: an action is allowed if ANY assigned role grants it.
                    foreach (var roleTypeId in roleTypeIds)
                    {
                        var rows = biz.GetRoleTypePermissions(roleTypeId) ?? new List<ModulePermissionRow>();
                        foreach (var row in rows)
                        {
                            if (string.IsNullOrWhiteSpace(row.ModuleKey)) continue;

                            if (_permissionsByModuleKey.TryGetValue(row.ModuleKey, out var existing))
                            {
                                existing.CanCreate |= row.CanCreate;
                                existing.CanRead   |= row.CanRead;
                                existing.CanUpdate |= row.CanUpdate;
                                existing.CanDelete |= row.CanDelete;
                            }
                            else
                            {
                                _permissionsByModuleKey[row.ModuleKey] = row;
                            }
                        }
                    }
                    _hasRoleAssigned = true;
                }
                catch (Exception ex)
                {
                    // Fail open to the legacy fallback rather than locking the user out
                    // because of a transient DB error.
                    _permissionsByModuleKey.Clear();
                    _hasRoleAssigned = false;
                    System.Diagnostics.Debug.WriteLine("ClsRoleAccessControl.Refresh error: " + ex.Message);
                }
            }

            // Outside the lock: listeners re-apply visibility on the UI thread.
            try { PermissionsChanged?.Invoke(); }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("ClsRoleAccessControl.PermissionsChanged: " + ex.Message);
            }
        }

        private static void EnsureLoaded()
        {
            if (_loadedForUserId != UserSession.UserID) Refresh();
        }

        public static bool IsAdmin
        {
            get { EnsureLoaded(); return _isAdmin; }
        }

        public static bool HasServer =>
            UserSession.isLocalServer || UserSession.isRemoteServer || UserSession.isHybridServer;

        // ── Permission checks ────────────────────────────────────────────────

        public static bool CanCreate(string moduleKey) => Check(moduleKey, r => r.CanCreate);
        public static bool CanUpdate(string moduleKey) => Check(moduleKey, r => r.CanUpdate);
        public static bool CanDelete(string moduleKey) => Check(moduleKey, r => r.CanDelete);

        /// <summary>Can the current user open this module at all? Everything in
        /// <see cref="AlwaysReadableModules"/> is open to everyone; the rest follows the role.</summary>
        public static bool CanRead(string moduleKey) =>
            AlwaysReadableModules.Contains(moduleKey ?? string.Empty) || Check(moduleKey, r => r.CanRead);

        public static bool Can(string moduleKey, RoleAction action) => action switch
        {
            RoleAction.Create => CanCreate(moduleKey),
            RoleAction.Read   => CanRead(moduleKey),
            RoleAction.Update => CanUpdate(moduleKey),
            RoleAction.Delete => CanDelete(moduleKey),
            _                 => false
        };

        /// <summary>Should this module appear in navigation/home at all? Folds in the legacy
        /// "requires a configured server" gate on top of the Read permission.</summary>
        public static bool IsModuleVisible(string moduleKey)
        {
            EnsureLoaded();
            if (string.IsNullOrWhiteSpace(moduleKey)) return true;

            if (!_hasRoleAssigned)
            {
                if (_isAdmin) return true;
                if (AdminAndServerRequiredModules.Contains(moduleKey) && !HasServer) return false;
            }

            return CanRead(moduleKey);
        }

        private static bool Check(string moduleKey, Func<ModulePermissionRow, bool> selector)
        {
            EnsureLoaded();
            if (string.IsNullOrWhiteSpace(moduleKey)) return true;

            if (_hasRoleAssigned)
            {
                // Role explicitly assigned: its saved flags are authoritative — for
                // administrators too, so what Manage Roles configures is what the user
                // actually gets. A module with no permission row (e.g. added after the
                // role was created) is treated as "not yet granted" — same as every
                // other module defaults to all-off until an admin turns it on.
                if (IsAdministratorAccount && AdminSafetyNetModules.Contains(moduleKey)) return true;

                if (_permissionsByModuleKey.TryGetValue(moduleKey, out var row)) return selector(row);

                // Key that isn't in the module catalogue at all (e.g. FITT360, AISettings —
                // screens reached programmatically that Manage Roles never lists). Those are
                // not governed by role permissions, so they stay reachable rather than
                // silently disappearing. Only trust this when the catalogue actually loaded.
                if (_sortOrderByModuleKey.Count > 0 && !_sortOrderByModuleKey.ContainsKey(moduleKey))
                    return true;

                // Known module with no row for this role -> not granted yet.
                return false;
            }

            // No role assigned yet -> legacy behaviour, unchanged from before this feature existed.
            if (_isAdmin) return true;
            return LegacyFallback(moduleKey);
        }

        /// <summary>Display order for a module (Add/Edit Module -> Sort Order).
        /// Unknown modules sort last, keeping their declared XAML order.</summary>
        public static int GetSortOrder(string moduleKey)
        {
            EnsureLoaded();
            if (!string.IsNullOrWhiteSpace(moduleKey) &&
                _sortOrderByModuleKey.TryGetValue(moduleKey, out int order))
                return order;

            return int.MaxValue;
        }

        /// <summary>True if at least one of the given modules is visible to the current user —
        /// handy for a group header/tab that should show whenever any item under it does.</summary>
        public static bool AnyVisible(params string[] moduleKeys) =>
            moduleKeys != null && moduleKeys.Any(IsModuleVisible);

        private static bool LegacyFallback(string moduleKey)
        {
            if (AlwaysVisibleModules.Contains(moduleKey)) return true;
            if (AdminOnlyModules.Contains(moduleKey)) return _isAdmin;
            if (AdminAndServerRequiredModules.Contains(moduleKey)) return _isAdmin && HasServer;

            // Unrecognized module key (not one of AegentVMS's known screens) -> default visible
            // rather than silently hiding something we don't have an opinion about.
            return true;
        }

        // ── UI helpers: the only place hide/show actually happens ───────────

        /// <summary>Walks each panel's direct children and collapses any ToggleButton/RadioButton
        /// (sidebar nav items) or Button (Home tiles) whose Tag is a moduleKey the user can't read.</summary>
        public static void ApplyNavigationVisibility(params Panel[] navPanels)
        {
            EnsureLoaded();
            if (navPanels == null) return;

            foreach (var panel in navPanels)
            {
                if (panel == null) continue;

                ApplySortOrder(panel);

                foreach (var child in panel.Children)
                {
                    if (child is FrameworkElement fe && fe.Tag is string moduleKey && !string.IsNullOrWhiteSpace(moduleKey))
                        fe.Visibility = IsModuleVisible(moduleKey) ? Visibility.Visible : Visibility.Collapsed;
                }
            }
        }

        /// <summary>
        /// Reorders a panel's module items (children whose Tag is a module key) to match the
        /// Sort Order configured in Add/Edit Module. Children without a module key keep their
        /// slot, so separators/spacers stay where the XAML put them.
        /// </summary>
        private static void ApplySortOrder(Panel panel)
        {
            if (panel == null || _sortOrderByModuleKey.Count == 0) return;

            var slots = new List<int>();
            var items = new List<FrameworkElement>();

            for (int i = 0; i < panel.Children.Count; i++)
            {
                if (panel.Children[i] is FrameworkElement fe &&
                    fe.Tag is string key && !string.IsNullOrWhiteSpace(key))
                {
                    slots.Add(i);
                    items.Add(fe);
                }
            }

            if (items.Count < 2) return;

            // OrderBy is stable, so modules sharing a Sort Order (or both unknown)
            // keep the order they were declared in.
            var sorted = items.OrderBy(fe => GetSortOrder(fe.Tag as string)).ToList();

            bool alreadyOrdered = true;
            for (int i = 0; i < items.Count; i++)
                if (!ReferenceEquals(items[i], sorted[i])) { alreadyOrdered = false; break; }

            if (alreadyOrdered) return;

            foreach (var fe in items) panel.Children.Remove(fe);

            // slots is ascending, so inserting in the same order lands each item
            // back in the right slot as the collection grows again.
            for (int i = 0; i < slots.Count; i++)
            {
                int index = slots[i] <= panel.Children.Count ? slots[i] : panel.Children.Count;
                panel.Children.Insert(index, sorted[i]);
            }
        }

        /// <summary>
        /// Same as <see cref="ApplyNavigationVisibility"/>, but treats several panels as ONE
        /// ordered group — Home's device tiles are split across two rows, and the Sort Order
        /// has to run across both rows rather than restart on each. Each panel keeps the number
        /// of module items it started with, so the row layout is unchanged.
        /// </summary>
        public static void ApplyOrderedGroup(params Panel[] panels)
        {
            EnsureLoaded();
            if (panels == null || panels.Length == 0) return;
            if (panels.Length == 1) { ApplyNavigationVisibility(panels[0]); return; }

            var panelSlots = new List<Panel>();
            var slotIndex  = new List<int>();
            var items      = new List<FrameworkElement>();

            foreach (var panel in panels)
            {
                if (panel == null) continue;
                for (int i = 0; i < panel.Children.Count; i++)
                {
                    if (panel.Children[i] is FrameworkElement fe &&
                        fe.Tag is string key && !string.IsNullOrWhiteSpace(key))
                    {
                        panelSlots.Add(panel);
                        slotIndex.Add(i);
                        items.Add(fe);
                    }
                }
            }

            if (items.Count > 1 && _sortOrderByModuleKey.Count > 0)
            {
                var sorted = items.OrderBy(fe => GetSortOrder(fe.Tag as string)).ToList();

                bool alreadyOrdered = true;
                for (int i = 0; i < items.Count; i++)
                    if (!ReferenceEquals(items[i], sorted[i])) { alreadyOrdered = false; break; }

                if (!alreadyOrdered)
                {
                    for (int i = 0; i < items.Count; i++)
                        panelSlots[i].Children.Remove(items[i]);

                    for (int i = 0; i < items.Count; i++)
                    {
                        var panel = panelSlots[i];
                        int index = slotIndex[i] <= panel.Children.Count ? slotIndex[i] : panel.Children.Count;
                        panel.Children.Insert(index, sorted[i]);
                    }
                }
            }

            foreach (var fe in items)
                fe.Visibility = IsModuleVisible(fe.Tag as string) ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>True when at least one module item in these panels is currently visible.</summary>
        public static bool HasVisibleModules(params Panel[] panels)
        {
            if (panels == null) return false;

            foreach (var panel in panels)
            {
                if (panel == null) continue;
                foreach (var child in panel.Children)
                {
                    if (child is FrameworkElement fe &&
                        fe.Tag is string key && !string.IsNullOrWhiteSpace(key) &&
                        fe.Visibility == Visibility.Visible)
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Shows a group header (sidebar group button, Home section title) only while at least
        /// one module underneath it is visible — a parent with no accessible children is hidden.
        /// Call after <see cref="ApplyNavigationVisibility"/> / <see cref="ApplyTileVisibility"/>.
        /// </summary>
        public static bool ApplyGroupVisibility(UIElement groupHeader, params Panel[] childPanels)
        {
            bool anyVisible = HasVisibleModules(childPanels);

            if (groupHeader != null)
                groupHeader.Visibility = anyVisible ? Visibility.Visible : Visibility.Collapsed;

            // Deliberately does NOT touch the panels themselves: the sidebar's sub-menus are
            // an accordion whose visibility belongs to the expand/collapse toggle, and a tile
            // grid whose children are all collapsed already occupies no space. Callers that
            // own their panel's visibility decide what to do with the return value.
            return anyVisible;
        }

        /// <summary>Same as <see cref="ApplyNavigationVisibility"/> — kept as a separate name so
        /// call sites read naturally whether they're applying this to sidebar nav or Home tiles.</summary>
        public static void ApplyTileVisibility(params Panel[] tilePanels) => ApplyNavigationVisibility(tilePanels);

        /// <summary>Gates a single Create/Update/Delete action control based on the module's
        /// permission. By default the control is hidden (and disabled) when denied — the right
        /// choice when only one state was ever specified for it (e.g. a Delete icon that simply
        /// isn't there without Delete rights). Pass <paramref name="collapseWhenDenied"/> = false
        /// for controls the spec calls out with an explicit "Enabled" / "Disabled" pair (e.g.
        /// Search Video's "Add New Evidence" — visible whenever the module is reachable, just
        /// greyed out without Create) — those stay visible and only toggle IsEnabled.</summary>
        public static void ApplyActionVisibility(ButtonBase button, string moduleKey, RoleAction action, bool collapseWhenDenied = true)
        {
            if (button == null) return;
            bool allowed = Can(moduleKey, action);
            button.IsEnabled  = allowed;
            button.Visibility = (!collapseWhenDenied || allowed) ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>Bulk form of <see cref="ApplyActionVisibility"/> for a screen with several
        /// action buttons tied to the same module (e.g. Search Video's Delete + Reserve buttons).</summary>
        public static void ApplyActionVisibility(string moduleKey, params (ButtonBase Button, RoleAction Action)[] actions)
        {
            foreach (var (button, action) in actions)
                ApplyActionVisibility(button, moduleKey, action);
        }
    }
}
