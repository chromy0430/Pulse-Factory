using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace PulseFactory.UI
{
    public sealed class DemolitionSilhouette : ScriptableRendererFeature
    {
        [SerializeField] private Shader silhouetteShader;
        private Material material;
        private SilhouettePass pass;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            material = silhouetteShader ? CoreUtils.CreateEngineMaterial(silhouetteShader) : null;
            pass = new SilhouettePass(material);
            pass.renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!material || !DemolitionOutlineTarget.IsVisibleTo(renderingData.cameraData.camera)) return;
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        private sealed class SilhouettePass : ScriptableRenderPass
        {
            private readonly Material material;
            private sealed class MaskData { public Material material; public DemolitionOutlineTarget.Part[] parts; }
            private sealed class CompositeData { public Material material; public TextureHandle mask; }

            public SilhouettePass(Material material) => this.material = material;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var camera = frame.Get<UniversalCameraData>().camera;
                if (!DemolitionOutlineTarget.IsVisibleTo(camera)) return;
                var resources = frame.Get<UniversalResourceData>();
                if (!resources.activeDepthTexture.IsValid() || !resources.activeColorTexture.IsValid()) return;
                var descriptor = graph.GetTextureDesc(resources.activeDepthTexture);
                descriptor.name = "Demolition silhouette mask";
                descriptor.colorFormat = GraphicsFormat.R8_UNorm;
                descriptor.depthBufferBits = DepthBits.None;
                descriptor.clearBuffer = true;
                descriptor.clearColor = Color.clear;
                descriptor.bindTextureMS = false;
                descriptor.filterMode = FilterMode.Bilinear;
                var mask = graph.CreateTexture(descriptor);
                using (var builder = graph.AddRasterRenderPass<MaskData>("Demolition silhouette mask", out var data))
                {
                    data.material = material;
                    data.parts = DemolitionOutlineTarget.Parts;
                    builder.SetRenderAttachment(mask, 0, AccessFlags.Write);
                    builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.Read);
                    builder.SetRenderFunc(static (MaskData data, RasterGraphContext context) =>
                    {
                        foreach (var part in data.parts)
                        {
                            if (!part.renderer || !part.renderer.enabled || !part.renderer.gameObject.activeInHierarchy)
                                continue;
                            for (int submesh = 0; submesh < part.submeshes; submesh++)
                                context.cmd.DrawRenderer(part.renderer, data.material, submesh, 0);
                        }
                    });
                }
                using (var builder = graph.AddRasterRenderPass<CompositeData>("Demolition silhouette edge", out var data))
                {
                    data.mask = mask;
                    data.material = material;
                    builder.UseTexture(mask, AccessFlags.Read);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (CompositeData data, RasterGraphContext context) =>
                        Blitter.BlitTexture(context.cmd, data.mask, new Vector4(1, 1, 0, 0), data.material, 1));
                }
            }
        }
    }

    internal static class DemolitionOutlineTarget
    {
        internal readonly struct Part
        {
            public readonly Renderer renderer;
            public readonly int submeshes;
            public Part(Renderer renderer, int submeshes) { this.renderer = renderer; this.submeshes = submeshes; }
        }

        private static Camera view;
        private static BuildingRuntime building;
        public static Part[] Parts { get; private set; } = Array.Empty<Part>();
        public static bool IsVisibleTo(Camera camera) => building && camera && camera == view && Parts.Length > 0;

        public static void Set(Camera camera, BuildingRuntime value)
        {
            if (view == camera && building == value) return;
            view = camera;
            building = value;
            if (!building)
            {
                Parts = Array.Empty<Part>();
                return;
            }

            var visual = building.transform.Find("Visual");
            if (!visual) visual = building.transform;
            var parts = new List<Part>();
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
            {
                Mesh mesh;
                if (renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter))
                    mesh = filter.sharedMesh;
                else if (renderer is SkinnedMeshRenderer skin)
                    mesh = skin.sharedMesh;
                else
                    continue;
                if (mesh) parts.Add(new Part(renderer, mesh.subMeshCount));
            }
            Parts = parts.ToArray();
        }
    }
}
