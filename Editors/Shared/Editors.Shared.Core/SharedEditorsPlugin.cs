using Editors.Shared.Core.Common;
using Editors.Shared.Core.Common.AnimationPlayer;
using Editors.Shared.Core.Common.BaseControl;
using Editors.Shared.Core.Editors.BoneMapping;
using Editors.Shared.Core.Editors.BoneMapping.View;
using Editors.Shared.Core.Editors.TextEditor;
using Editors.Shared.Core.Editors.VariantMeshDefinition;
using Editors.Shared.Core.ImportExport;
using Editors.Shared.Core.ImportExport.Exporting;
using Editors.Shared.Core.ImportExport.Importing;
using Microsoft.Extensions.DependencyInjection;
using Shared.Core.Plugins;
using Shared.Core.ToolCreation;

[assembly: AssetEditorPlugin(typeof(Editors.Shared.Core.SharedEditorsPlugin))]

namespace Editors.Shared.Core
{
    public class SharedEditorsPlugin : AssetEditorPlugin
    {
        public static readonly EditorId VariantMeshTextEditor = new("XML_VariantMesh_Editor");
        public static readonly EditorId TextEditor = new("XML_Editor");

        public override PluginInfo Info => new("shared-editors", "Shared editor services and Text Editor");

        public override void ConfigureServices(IServiceCollection serviceCollection)
        {
            serviceCollection.AddTransient<VariantMeshToXmlConverter>();
            serviceCollection.AddTransient<TextEditorViewModel<VariantMeshToXmlConverter>>();

            serviceCollection.AddTransient<TextEditorView>();
            serviceCollection.AddTransient<DefaultTextConverter>();
            serviceCollection.AddTransient<TextEditorViewModel<DefaultTextConverter>>();


            serviceCollection.AddScoped<BoneMappingView>();
            serviceCollection.AddScoped<BoneMappingViewModel>();


            serviceCollection.AddScoped<SceneObjectEditor>();
            serviceCollection.AddScoped<AnimationPlayerViewModel>();
            serviceCollection.AddScoped<SceneObjectViewModelBuilder>();
            serviceCollection.AddScoped<EditorHostView>();

            serviceCollection.AddScoped<IEditorHostParameters, EditorHostParameters>();

            // The Export and Import windows. Plugins add the formats, as IExporterViewModel and IImporterViewModel.
            RegisterWindow<ExportWindow>(serviceCollection);
            serviceCollection.AddTransient<ExporterCoreViewModel>();
            serviceCollection.AddTransient<IExportFileContextMenuHelper, ExportFileContextMenuHelper>();
            serviceCollection.AddTransient<DisplayExportFileToolCommand>();

            RegisterWindow<ImportWindow>(serviceCollection);
            serviceCollection.AddTransient<ImporterCoreViewModel>();
            serviceCollection.AddTransient<DisplayImportFileToolCommand>();
        }

        public override void Register(IPluginRegistrar registrar)
        {
            registrar
                .AddEditor<TextEditorViewModel<VariantMeshToXmlConverter>, TextEditorView>(VariantMeshTextEditor, "Variant Mesh Text Editor")
                .AddExtension(".variantmeshdefinition", EditorPriority.High);

            var textEditor = registrar
                .AddEditor<TextEditorViewModel<DefaultTextConverter>, TextEditorView>(TextEditor, "Text Editor")
                .AddToToolsMenu(ToolsMenuSection.Misc);

            foreach (var extension in DefaultTextConverter.Extensions)
                textEditor.AddExtension(extension, EditorPriority.Default);
        }
    }
}
