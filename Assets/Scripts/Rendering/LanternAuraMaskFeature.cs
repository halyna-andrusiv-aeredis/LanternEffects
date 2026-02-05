using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

public class LanternAuraMaskFeature : ScriptableRendererFeature
{
    public enum DebugView
    {
        None,
        Mask,
        BlurH,
        BlurV
    }

    [System.Serializable]
    public class Settings
    {
        [Header("What to render into the mask")]
        public LayerMask lanternLayer = ~0;
       
        public Material maskOverrideMaterial;

        [Header("When")]
        public RenderPassEvent passEvent = RenderPassEvent.BeforeRenderingPostProcessing;

        [Header("Glow")]
        public Material blurCompositeMaterial; // Hidden/Lantern/BlurComposite
        [Range(1, 4)] public int downsample = 2;
        public Color glowColor = new Color(1f, 0.85f, 0.3f, 1);
        [Range(0f, 50f)] public float baseIntensity = 1.2f;

        [Header("Debug (fullscreen)")]
        public DebugView debugView = DebugView.None;
        public Material debugBlitMaterial; // Hidden/Lantern/DebugMask (shows _MaskTex as grayscale)
        
        [Range(1f, 20f)] public float blurRadius = 6f;
        
    }

    public Settings settings = new Settings();
    LanternAuraPass _pass;

    public override void Create()
    {
        _pass = new LanternAuraPass(settings)
        {
            renderPassEvent = settings.passEvent
        };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (settings.maskOverrideMaterial == null)
            return;

        if (settings.debugView == DebugView.None && settings.blurCompositeMaterial == null)
            return;

        renderer.EnqueuePass(_pass);
    }

    class LanternAuraPass : ScriptableRenderPass
    {
        readonly Settings _s;

        static readonly List<ShaderTagId> k_ShaderTags = new()
        {
            new ShaderTagId("UniversalForward"),
            new ShaderTagId("UniversalForwardOnly"),
            new ShaderTagId("SRPDefaultUnlit"),
        };

        static readonly int _DebugTexId    = Shader.PropertyToID("_MaskTex");

        static readonly int _SourceTexId   = Shader.PropertyToID("_SourceTex");
        static readonly int _GlowTexId     = Shader.PropertyToID("_GlowTex");
        static readonly int _GlowColorId   = Shader.PropertyToID("_GlowColor");
        static readonly int _IntensityId   = Shader.PropertyToID("_Intensity");
        static readonly int _GlobalPulseId = Shader.PropertyToID("_LanternAuraIntensity");

        public LanternAuraPass(Settings s) => _s = s;

        class PassData
        {
            public TextureHandle src;
            public RendererListHandle rl;
            public TextureHandle cameraColor;
        }

        public override void RecordRenderGraph(RenderGraph rg, ContextContainer frameData)
        {
            var res  = frameData.Get<UniversalResourceData>();
            var camD = frameData.Get<UniversalCameraData>();
            var renD = frameData.Get<UniversalRenderingData>();

            var cameraColor = res.activeColorTexture;

            // Base desc derived from camera color
            var desc = rg.GetTextureDesc(cameraColor);
            desc.clearBuffer = true;
            desc.clearColor = Color.black;
            desc.depthBufferBits = DepthBits.None;
            desc.msaaSamples = MSAASamples.None;
            desc.colorFormat = GraphicsFormat.R8_UNorm;

            int ds = Mathf.Max(1, _s.downsample);
            desc.width  = Mathf.Max(1, desc.width / ds);
            desc.height = Mathf.Max(1, desc.height / ds);

            // Textures
            var maskDesc = desc; maskDesc.name = "LanternAura_Mask";
            var maskTex = rg.CreateTexture(maskDesc);

            var blurHDesc = desc; blurHDesc.name = "LanternAura_BlurH";
            var blurVDesc = desc; blurVDesc.name = "LanternAura_BlurV";
            var blurHTex = rg.CreateTexture(blurHDesc);
            var blurVTex = rg.CreateTexture(blurVDesc);

            // 1) Mask
            using (var b = rg.AddRasterRenderPass<PassData>("Lantern Aura - Mask", out var pd))
            {
                var sorting = new SortingSettings(camD.camera) { criteria = SortingCriteria.CommonOpaque };

                var dsDraw = new DrawingSettings(k_ShaderTags[0], sorting)
                {
                    overrideMaterial = _s.maskOverrideMaterial,
                    enableInstancing = true,
                    perObjectData = PerObjectData.None
                };
                for (int i = 1; i < k_ShaderTags.Count; i++)
                    dsDraw.SetShaderPassName(i, k_ShaderTags[i]);

                var fs = new FilteringSettings(RenderQueueRange.all, _s.lanternLayer);
                var rlp = new RendererListParams(renD.cullResults, dsDraw, fs);
                pd.rl = rg.CreateRendererList(rlp);

                b.SetRenderAttachment(maskTex, 0);
                b.UseRendererList(pd.rl);

                b.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
                {
                    ctx.cmd.DrawRendererList(data.rl);
                });
            }

            // 2) Blur H
            if (_s.blurCompositeMaterial != null)
            {
                using (var b = rg.AddRasterRenderPass<PassData>("Lantern Aura - Blur H", out var pd))
                {
                    pd.src = maskTex;

                    b.SetRenderAttachment(blurHTex, 0);
                    b.UseTexture(maskTex, AccessFlags.Read);

                    b.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.ClearRenderTarget(false, true, Color.black);
                        var mat = _s.blurCompositeMaterial;
                        mat.SetTexture(_SourceTexId, data.src);
                        mat.SetFloat("_BlurRadius", _s.blurRadius);
                        CoreUtils.DrawFullScreen(ctx.cmd, mat, shaderPassId: 0);
                    });
                }

                // 3) Blur V
                using (var b = rg.AddRasterRenderPass<PassData>("Lantern Aura - Blur V", out var pd))
                {
                    pd.src = blurHTex;

                    b.SetRenderAttachment(blurVTex, 0);
                    b.UseTexture(blurHTex, AccessFlags.Read);

                    b.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
                    {
                        ctx.cmd.ClearRenderTarget(false, true, Color.black);
                        var mat = _s.blurCompositeMaterial;
                        mat.SetTexture("_SourceTexV", data.src);
                        mat.SetFloat("_BlurRadius", _s.blurRadius);
                        CoreUtils.DrawFullScreen(ctx.cmd, mat, shaderPassId: 1);
                    });
                }
            }

            // DEBUG fullscreen output (early out)
            if (_s.debugView != DebugView.None)
            {
                if (_s.debugBlitMaterial == null)
                    return;

                TextureHandle toShow = maskTex;
                if (_s.debugView == DebugView.BlurH) toShow = blurHTex;
                if (_s.debugView == DebugView.BlurV) toShow = blurVTex;

                using (var b = rg.AddRasterRenderPass<PassData>("Lantern Aura - DEBUG VIEW", out var pd))
                {
                    pd.src = toShow;
                    pd.cameraColor = cameraColor;

                    b.SetRenderAttachment(cameraColor, 0);
                    b.UseTexture(toShow, AccessFlags.Read);

                    b.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
                    {
                        _s.debugBlitMaterial.SetTexture(_DebugTexId, data.src);
                        CoreUtils.DrawFullScreen(ctx.cmd, _s.debugBlitMaterial, shaderPassId: 0);
                    });
                }

                return;
            }

            // 4) Composite (only if no debug)
            if (_s.blurCompositeMaterial == null)
                return;

            using (var b = rg.AddRasterRenderPass<PassData>("Lantern Aura - Composite", out var pd))
            {
                pd.src = blurVTex;
                pd.cameraColor = cameraColor;
                
                b.SetRenderAttachment(cameraColor, 0);
                b.UseTexture(blurVTex, AccessFlags.Read);
                b.UseTexture(maskTex, AccessFlags.Read);
                b.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
                {
                    float pulse01 = Shader.GetGlobalFloat(_GlobalPulseId);
                    float intensity = _s.baseIntensity * Mathf.Clamp01(pulse01);

                    var mat = _s.blurCompositeMaterial;
                    mat.SetTexture(_GlowTexId, data.src);
                    mat.SetColor(_GlowColorId, _s.glowColor);
                    mat.SetFloat(_IntensityId, intensity);
                    mat.SetTexture("_MaskTex", maskTex);
                    CoreUtils.DrawFullScreen(ctx.cmd, mat, shaderPassId: 2);
                });
            }
        }
    }
}
