namespace Shared.Ui.BaseDialogs.PackFileTree.ContextMenu
{
    // The File Explorer's shared submenus. A registration's path is made of these keys, so its submenu is named in the
    // user's language; a path segment that isn't a key, such as a plugin's own "My Tools", is shown as it's written
    public static class ContextMenuGroups
    {
        public const string New = "FileExplorer.ContextMenu.Group.New";
        public const string Import = "FileExplorer.ContextMenu.Group.Import";
        public const string ExportAs = "FileExplorer.ContextMenu.Group.ExportAs";
        public const string OpenWith = "FileExplorer.ContextMenu.Group.OpenWith";
        public const string Reports = "FileExplorer.ContextMenu.Group.Reports";
    }
}
