using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SwordAndSpirit.Game
{
    /// <summary>Keeps the game at 60 frames a second. If the computer cannot keep up, it draws slightly fewer pixels and sharpens the result.</summary>
    class SteadyPicture
    {
        const float Slow = 1f / 57f, Least = 0.62f, Step = 0.09f;

        UniversalRenderPipelineAsset pipeline; float normal = 1f, wanted = -1f, smooth = 1f / 60f, late, settle = 3f; UpscalingFilterSelection filter;

        public float Scale => pipeline != null ? pipeline.renderScale : 1f;

        /// <param name="sharpness">the share of the screen's own resolution to start from</param>
        /// <param name="on">whether it may go lower than that to stay smooth</param>
        public void Tick(float dt, float sharpness, bool on)
        {
            if (pipeline == null)
            {
                pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (pipeline == null) { return; }
                normal = pipeline.renderScale; filter = pipeline.upscalingFilter; pipeline.upscalingFilter = UpscalingFilterSelection.FSR;
            }
            if (sharpness != wanted) { wanted = sharpness; pipeline.renderScale = Mathf.Clamp(sharpness, 0.4f, 1f); }
            if (!on) { return; }
            settle -= dt; if (settle > 0f || !Application.isFocused || dt > 0.1f) { return; } // loading and switching windows do not count
            smooth = Mathf.Lerp(smooth, dt, 0.06f); late = smooth > Slow ? late + dt : 0f;
            if (late < 1.2f || pipeline.renderScale <= Least) { return; }
            pipeline.renderScale = Mathf.Max(Least, pipeline.renderScale - Step); late = 0f; settle = 0.8f; smooth = 1f / 60f;
        }

        // The pipeline is an asset. Leave it as it was found.
        public void Restore() { if (pipeline != null) { pipeline.renderScale = normal; pipeline.upscalingFilter = filter; pipeline = null; } }
    }
}
