using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace AssetEditor.ViewModels
{
    public class RecentPackFileItem(string header, Action execute)
    {
        public static RecentPackFileItem Separator { get; } = new(string.Empty, () => { }) { IsSeparator = true };

        public string Header { get; } = header;
        public bool IsSeparator { get; private init; }
        public ICommand Command { get; } = new RelayCommand(execute);
    }
}
