using Editors.TextureImportExport.Exporting;
using Editors.TextureImportExport.Exporting.Exporters.DdsToMaterialPng;
using Editors.TextureImportExport.Exporting.Exporters.DdsToNormalPng;
using Editors.TextureImportExport.Exporting.Exporters.DdsToPng;
using Editors.TextureImportExport.Exporting.Presentation.DdsToMaterialPng;
using Editors.TextureImportExport.Exporting.Presentation.DdsToNormalPng;
using Editors.TextureImportExport.Exporting.Presentation.DdsToPng;
using Editors.TextureImportExport.Importing;
using Editors.TextureImportExport.Importing.Presentation.PngToDds;
using Microsoft.Extensions.DependencyInjection;
using Shared.Core.Plugins;
using Shared.Ui.BaseDialogs.PackFileTree.ContextMenu;

[assembly: AssetEditorPlugin(typeof(Editors.TextureImportExport.TextureImportExportPlugin))]

namespace Editors.TextureImportExport
{
    /// <summary>Adds PNG and DDS to the Export and Import windows, which are part of Editors.Shared.Core.</summary>
    public class TextureImportExportPlugin : AssetEditorPlugin
    {
        public override PluginInfo Info => new("texture-import-export", "Texture Import and Export (PNG/DDS)");

        public override void ConfigureServices(IServiceCollection services)
        {
            // Exporters
            services.AddTransient<IExporterViewModel, DdsToPngExporterViewModel>();
            services.AddTransient<ExportDdsAsPngCommand>();
            services.AddTransient<IExporterViewModel, DdsToMaterialPngViewModel>();
            services.AddTransient<ExportDdsAsMaterialPngCommand>();
            services.AddTransient<IExporterViewModel, DdsToNormalPngViewModel>();
            services.AddTransient<ExportDdsAsNormalPngCommand>();
            services.AddTransient<IDdsToMaterialPngExporter, DdsToMaterialPngExporter>();
            services.AddTransient<DdsToPngExporter>();
            services.AddTransient<IDdsToNormalPngExporter, DdsToNormalPngExporter>();

            // Importers
            services.AddTransient<IImporterViewModel, PngToDdsImporterViewModel>();
            services.AddTransient<ImportPngAsDdsCommand>();
            services.AddSingleton<IPackFileContextMenuRegistration, TextureImportExportPackFileContextMenuRegistration>();

            services.AddScoped<IImageSaveHandler, SystemImageSaveHandler>();
        }
    }

    public class TextureImportExportPackFileContextMenuRegistration : IPackFileContextMenuRegistration
    {
        public void Register(PackFileContextMenuRegistry registry)
        {
            registry.RegisterPackFileContextMenuItem<ImportPngAsDdsCommand>(ContextMenuType.MainApplication, path: ContextMenuGroups.Import, priority: 12, ContextMenuCluster.ContentTransfer);
            registry.RegisterPackFileContextMenuItem<ExportDdsAsPngCommand>(ContextMenuType.MainApplication, path: ContextMenuGroups.ExportAs, priority: 21, ContextMenuCluster.ContentTransfer);
            registry.RegisterPackFileContextMenuItem<ExportDdsAsMaterialPngCommand>(ContextMenuType.MainApplication, path: ContextMenuGroups.ExportAs, priority: 22, ContextMenuCluster.ContentTransfer);
            registry.RegisterPackFileContextMenuItem<ExportDdsAsNormalPngCommand>(ContextMenuType.MainApplication, path: ContextMenuGroups.ExportAs, priority: 23, ContextMenuCluster.ContentTransfer);
        }
    }
}
