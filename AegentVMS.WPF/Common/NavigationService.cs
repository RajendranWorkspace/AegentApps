using System.Windows.Controls;

namespace AegentVMS.WPF.Common
{
    public class NavigationService
    {
        private ContentControl? _contentArea;

        /// <summary>The UserControl currently hosted in the content area, or null.</summary>
        public UserControl? CurrentPage => _contentArea?.Content as UserControl;

        public void Initialize(ContentControl contentArea)
        {
            _contentArea = contentArea;
        }

        public void NavigateTo(UserControl page)
        {
            if (_contentArea != null)
                _contentArea.Content = page;
        }

        public void Clear()
        {
            if (_contentArea != null)
                _contentArea.Content = null;
        }
    }
}
