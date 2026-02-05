using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Kawase
{
    public class KawaseBlurMagicFeature : ScriptableRendererFeature
    {
        public enum DebugView { None, Mask, Blur, Ring }

        [Serializable]
        public class Settings
        {
            public Material kawaseMaterial;
            public Material maskOverrideMaterial;
            public LayerMask lanternLayer = ~0;
            public bool seeThroughWalls = true;

            [Range(1, 4)] public int downsample = 2;
            [Range(1, 6)] public int iterations = 3;
            [Range(0.25f, 4f)] public float offset = 1.0f;

            public Color glowColor = new Color(1f, 0.85f, 0.3f, 1f);
            [Range(0f, 10f)] public float intensity = 1.5f;

            public RenderPassEvent passEvent = RenderPassEvent.AfterRenderingOpaques;
            public DebugView debugView = DebugView.None;
            
            [Header("Shimmer Settings")]
            [Range(5f, 100f)] public float shimmerScale = 40f;
            [Range(0.1f, 10f)] public float shimmerSpeed = 2f;
            [Range(0f, 1f)] public float shimmerIntensity = 0.5f;
            
            [Header("Shimmer Settings")]
            public bool useShimmer = true;
        }

        public Settings settings = new Settings();
        KawasePass _pass;

        public override void Create()
        {
            _pass = new KawasePass(settings) { renderPassEvent = settings.passEvent };
            _pass.ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (settings.kawaseMaterial == null || settings.maskOverrideMaterial == null) return;
            renderer.EnqueuePass(_pass);
        }

        class KawasePass : ScriptableRenderPass
        {
            readonly Settings _s;
            static readonly int _OffsetId = Shader.PropertyToID("_Offset");
            static readonly int _GlowColorId = Shader.PropertyToID("_GlowColor");
            static readonly int _GlowIntensityId = Shader.PropertyToID("_GlowIntensity");
            static readonly int _MaskTexId = Shader.PropertyToID("_MaskTex");
            static readonly int _GlowTexId = Shader.PropertyToID("_GlowTex");
            static readonly int _ShimmerScaleId = Shader.PropertyToID("_ShimmerScale");
            static readonly int _ShimmerSpeedId = Shader.PropertyToID("_ShimmerSpeed");
            static readonly int _ShimmerIntensityId = Shader.PropertyToID("_ShimmerIntensity");

            public KawasePass(Settings s) => _s = s;

            class PassData
            {
                public TextureHandle src;
                public TextureHandle mask;
                public TextureHandle glow;
                public RendererListHandle rl;
            }

            public override void RecordRenderGraph(RenderGraph rg, ContextContainer frameData)
            {
                var res = frameData.Get<UniversalResourceData>();
                var camD = frameData.Get<UniversalCameraData>();
                var renD = frameData.Get<UniversalRenderingData>();

                TextureHandle cameraColor = res.activeColorTexture;
                TextureHandle cameraDepth = res.activeDepthTexture;

                if (!cameraColor.IsValid()) return;

                // 1. ПОВНОРОЗМІРНА МАСКА (для коректного ZTest)
                var fullDesc = rg.GetTextureDesc(cameraColor);
                fullDesc.name = "Kawase_FullResMask";
                fullDesc.colorFormat = GraphicsFormat.R8G8B8A8_UNorm;
                fullDesc.clearBuffer = true;
                fullDesc.clearColor = Color.black;
                fullDesc.depthBufferBits = 0; 

                TextureHandle fullMask = rg.CreateTexture(fullDesc);

                using (var b = rg.AddRasterRenderPass<PassData>("Kawase - Render Mask", out var pd))
                {
                    var sorting = new SortingSettings(camD.camera) { criteria = SortingCriteria.CommonOpaque };
    
                    // Вказуємо основний пас (індекс 0)
                    var drawingSettings = new DrawingSettings(new ShaderTagId("UniversalForward"), sorting);
    
                    // Додаємо інші можливі теги через SetShaderPassName
                    // Використовуємо індекс i, щоб додати кілька пасів у чергу пошуку
                    drawingSettings.SetShaderPassName(1, new ShaderTagId("UniversalForwardOnly"));
                    drawingSettings.SetShaderPassName(2, new ShaderTagId("SRPDefaultUnlit"));
                    drawingSettings.SetShaderPassName(3, new ShaderTagId("LightweightForward"));
    
                    drawingSettings.overrideMaterial = _s.maskOverrideMaterial;
                    drawingSettings.overrideMaterialPassIndex = _s.seeThroughWalls ? 0 : 1;

                    var filter = new FilteringSettings(RenderQueueRange.opaque, _s.lanternLayer);
                    pd.rl = rg.CreateRendererList(new RendererListParams(renD.cullResults, drawingSettings, filter));

                    b.UseRendererList(pd.rl);
                    b.SetRenderAttachment(fullMask, 0);

                    // Occlusion: використовуємо глибину сцени
                    if (!_s.seeThroughWalls && cameraDepth.IsValid())
                        b.SetRenderAttachmentDepth(cameraDepth, AccessFlags.Read);

                    b.SetRenderFunc((PassData data, RasterGraphContext ctx) => {
                        ctx.cmd.ClearRenderTarget(false, true, Color.black);
                        ctx.cmd.DrawRendererList(data.rl);
                    });
                }

                // 2. ДАУНСЕМПЛ МАСКИ ДЛЯ БЛЮРУ
                var downDesc = fullDesc;
                int ds = Mathf.Max(1, _s.downsample);
                downDesc.width = Mathf.Max(1, downDesc.width / ds);
                downDesc.height = Mathf.Max(1, downDesc.height / ds);
                downDesc.name = "Kawase_Mask_Downsampled";
                TextureHandle maskTex = rg.CreateTexture(downDesc);
                ExecuteBlit(rg, "Kawase - Downsample", fullMask, maskTex, 2);

                if (_s.debugView == DebugView.Mask) { BlitDebug(rg, maskTex, cameraColor); return; }

                // 3. BLUR (Down/Up)
                int iters = Mathf.Clamp(_s.iterations, 1, 6);
                TextureHandle lastDown = maskTex;
                TextureHandle[] downSteps = new TextureHandle[iters];
                for (int i = 0; i < iters; i++) {
                    var d = rg.GetTextureDesc(lastDown);
                    d.width = Mathf.Max(1, d.width / 2);
                    d.height = Mathf.Max(1, d.height / 2);
                    downSteps[i] = rg.CreateTexture(d);
                    ExecuteBlit(rg, $"Kawase - Down {i}", lastDown, downSteps[i], 0);
                    lastDown = downSteps[i];
                }
                TextureHandle lastUp = lastDown;
                for (int i = iters - 1; i >= 0; i--) {
                    var u = rg.GetTextureDesc(downSteps[i]);
                    var upTex = rg.CreateTexture(u);
                    ExecuteBlit(rg, $"Kawase - Up {i}", lastUp, upTex, 1);
                    lastUp = upTex;
                }

                if (_s.debugView == DebugView.Blur) { BlitDebug(rg, lastUp, cameraColor); return; }

                // 4. RING
                var ringTex = rg.CreateTexture(downDesc);
                using (var b = rg.AddRasterRenderPass<PassData>("Kawase - Ring", out var pd)) {
                    pd.src = lastUp; pd.mask = maskTex;
                    b.UseTexture(pd.src); b.UseTexture(pd.mask);
                    b.SetRenderAttachment(ringTex, 0);
                    b.SetRenderFunc((PassData data, RasterGraphContext ctx) => {
                        _s.kawaseMaterial.SetTexture(_MaskTexId, data.mask);
                        Blitter.BlitTexture(ctx.cmd, data.src, Vector4.one, _s.kawaseMaterial, 3);
                    });
                }

                if (_s.debugView == DebugView.Ring) { BlitDebug(rg, ringTex, cameraColor); return; }

                // 5. COMPOSITE
                var sceneCopy = rg.CreateTexture(rg.GetTextureDesc(cameraColor));
                ExecuteBlit(rg, "Kawase - Copy Scene", cameraColor, sceneCopy, 2);

                using (var b = rg.AddRasterRenderPass<PassData>("Kawase - Composite", out var pd)) {
                    pd.src = sceneCopy; pd.glow = ringTex;
                    b.UseTexture(pd.src); b.UseTexture(pd.glow);
                    b.SetRenderAttachment(cameraColor, 0);
                    b.SetRenderFunc((PassData data, RasterGraphContext ctx) => {
                        _s.kawaseMaterial.SetColor(_GlowColorId, _s.glowColor);
                        _s.kawaseMaterial.SetFloat(_GlowIntensityId, _s.intensity);
                        _s.kawaseMaterial.SetTexture(_GlowTexId, data.glow);
                        
                        _s.kawaseMaterial.SetFloat(_ShimmerScaleId, _s.shimmerScale);
                        _s.kawaseMaterial.SetFloat(_ShimmerSpeedId, _s.shimmerSpeed);
                        _s.kawaseMaterial.SetFloat(_ShimmerIntensityId, _s.shimmerIntensity);
                        
                        if (_s.useShimmer)
                            _s.kawaseMaterial.EnableKeyword("_USE_SHIMMER");
                        else
                            _s.kawaseMaterial.DisableKeyword("_USE_SHIMMER");
                        
                        Blitter.BlitTexture(ctx.cmd, data.src, Vector4.one, _s.kawaseMaterial, 4);
                    });
                }
            }

            void ExecuteBlit(RenderGraph rg, string name, TextureHandle src, TextureHandle dst, int pass) {
                using (var b = rg.AddRasterRenderPass<PassData>(name, out var pd)) {
                    pd.src = src; b.UseTexture(src); b.SetRenderAttachment(dst, 0);
                    b.SetRenderFunc((PassData data, RasterGraphContext ctx) => {
                        _s.kawaseMaterial.SetFloat(_OffsetId, _s.offset);
                        Blitter.BlitTexture(ctx.cmd, data.src, Vector4.one, _s.kawaseMaterial, pass);
                    });
                }
            }
            void BlitDebug(RenderGraph rg, TextureHandle src, TextureHandle dst) => ExecuteBlit(rg, "Kawase - Debug", src, dst, 2);
        }
    }
}