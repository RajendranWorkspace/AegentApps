using System;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace AegentVMS.WPF.Common
{
    /// <summary>
    /// Helpers for the Device <c>LiveDetails</c> column, which stores one or
    /// more sibling XML sections in a single string:
    ///
    /// <code>
    ///   &lt;LiveDetails&gt;…&lt;/LiveDetails&gt;&lt;DeviceDiscovery&gt;…&lt;/DeviceDiscovery&gt;
    /// </code>
    ///
    ///  • <c>&lt;LiveDetails&gt;</c> — live-feed / protocol settings (format unchanged).
    ///  • <c>&lt;DeviceDiscovery&gt;</c> — details of the device the user picked in the
    ///    Device Discovery popup on the Device Registration screen. Independent of
    ///    the LiveDetails section and written only for the selected device.
    ///
    /// Rows written before this change contain just the single
    /// <c>&lt;LiveDetails&gt;</c> root, so every reader must go through
    /// <see cref="TryGetSection"/> instead of <c>XElement.Parse</c> — parsing the
    /// combined string directly throws on the second root element.
    /// </summary>
    public static class LiveDetailsXml
    {
        public const string LiveSectionName      = "LiveDetails";
        public const string DiscoverySectionName = "DeviceDiscovery";

        /// <summary>
        /// Extracts one XML section by root-element name from a stored column
        /// value that may contain one section (old rows) or several sibling
        /// sections (new rows). Returns <c>null</c> when the value is empty,
        /// malformed, or has no section of that name.
        /// </summary>
        public static XElement? TryGetSection(string? stored, string sectionName)
        {
            if (string.IsNullOrWhiteSpace(stored)) return null;
            try
            {
                // Wrapping makes single-root and multi-root values parse alike.
                var wrapper = XElement.Parse("<_sections>" + stored + "</_sections>");
                return wrapper.Elements()
                              .FirstOrDefault(e => string.Equals(e.Name.LocalName, sectionName,
                                                                 StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>The <c>&lt;LiveDetails&gt;</c> section, or null when absent.</summary>
        public static XElement? TryGetLiveDetails(string? stored)
            => TryGetSection(stored, LiveSectionName);

        /// <summary>The <c>&lt;DeviceDiscovery&gt;</c> section, or null when absent.</summary>
        public static XElement? TryGetDeviceDiscovery(string? stored)
            => TryGetSection(stored, DiscoverySectionName);

        /// <summary>
        /// Combines sections into the stored string form. Null entries are
        /// skipped; an empty result is returned as <see cref="string.Empty"/>.
        /// </summary>
        public static string Combine(params XElement?[] sections)
        {
            var sb = new StringBuilder();
            foreach (var section in sections)
                if (section != null)
                    sb.Append(section.ToString(SaveOptions.DisableFormatting));
            return sb.ToString();
        }

        /// <summary>
        /// Replaces (or appends) one section in a stored value while preserving
        /// every other section unchanged. Used when a feature rewrites its own
        /// section — e.g. a LiveDetails rebuild after an RTSP refresh — so the
        /// sibling DeviceDiscovery section is not lost.
        /// </summary>
        public static string ReplaceSection(string? stored, XElement newSection)
        {
            if (newSection == null) throw new ArgumentNullException(nameof(newSection));
            if (string.IsNullOrWhiteSpace(stored)) return Combine(newSection);

            try
            {
                var wrapper  = XElement.Parse("<_sections>" + stored + "</_sections>");
                var sections = wrapper.Elements().ToList();
                bool replaced = false;
                for (int i = 0; i < sections.Count; i++)
                {
                    if (string.Equals(sections[i].Name.LocalName, newSection.Name.LocalName,
                                      StringComparison.OrdinalIgnoreCase))
                    {
                        sections[i] = newSection;
                        replaced = true;
                    }
                }
                if (!replaced) sections.Add(newSection);
                return Combine(sections.ToArray());
            }
            catch
            {
                // Malformed stored value — fall back to just the new section.
                return Combine(newSection);
            }
        }
    }
}
