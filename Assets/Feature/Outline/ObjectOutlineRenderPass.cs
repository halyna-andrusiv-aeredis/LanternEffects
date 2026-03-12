using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

public class ObjectOutlineRenderPass : ScriptableRenderPass
{
    ObjectOutlineRendererFeature.Settings settings;
    Material outlineMaterial;

    static readonly int OutlineColorId =
        Shader.PropertyToID("_OutlineColor");

    static readonly int OutlineThicknessId =
        Shader.PropertyToID("_OutlineThickness");

    public ObjectOutlineRenderPass(
        ObjectOutlineRendererFeature.Settings settings)
    {
        this.settings = settings;
        renderPassEvent = settings.passEvent;

        var shader = Shader.Find("Hidden/ObjectOutline");
        outlineMaterial = new Material(shader);
    }

    class PassData
    {
        public RendererListHandle rendererList;
        public Material material;
        public Color color;
        public float thickness;
    }

    public override void RecordRenderGraph(
        RenderGraph renderGraph,
        ContextContainer frameData)
    {
        var renderingData = frameData.Get<UniversalRenderingData>();
        var cameraData = frameData.Get<UniversalCameraData>();
        var resourceData = frameData.Get<UniversalResourceData>();
        
        var sortingSettings = new SortingSettings(cameraData.camera) { criteria = SortingCriteria.CommonOpaque };
        var drawingSettings =
            new DrawingSettings(new ShaderTagId("UniversalForward"), sortingSettings)
        {
            overrideMaterial = outlineMaterial
        };

        var filteringSettings =
            new FilteringSettings(
                RenderQueueRange.opaque,
                settings.layerMask);

        var rendererListParams =
            new RendererListParams(
                renderingData.cullResults,
                drawingSettings,
                filteringSettings);

        var rendererList =
            renderGraph.CreateRendererList(rendererListParams);

        using var builder =
            renderGraph.AddRasterRenderPass<PassData>(
                "Object Outline Pass",
                out var passData);
        
        passData.rendererList = rendererList;
        passData.material = outlineMaterial;
        passData.color = settings.outlineColor;
        passData.thickness = settings.outlineThickness;

        builder.UseRendererList(rendererList);

        builder.SetRenderAttachment(
            resourceData.cameraColor,
            0,
            AccessFlags.Write);

        builder.SetRenderAttachmentDepth(
            resourceData.cameraDepth,
            AccessFlags.Write);

        builder.SetRenderFunc((PassData data, RasterGraphContext context) =>
        {
            data.material.SetColor(OutlineColorId, data.color);
            data.material.SetFloat(OutlineThicknessId, data.thickness);

            context.cmd.DrawRendererList(data.rendererList);
        });
    }
}