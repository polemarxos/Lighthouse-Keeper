using UnityEngine;

namespace Lighthouse
{
    /// <summary>Blurs the view through dirty lamp-room glass (built-in pipeline image effect on the camera).</summary>
    [RequireComponent(typeof(Camera))]
    public class GlassBlur : MonoBehaviour
    {
        public float amount;
        Material mat;

        void Awake()
        {
            var sh = Shader.Find("Lighthouse/Blur");
            if (sh != null && sh.isSupported) mat = new Material(sh);
            else enabled = false;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (mat == null || amount <= 0.01f) { Graphics.Blit(src, dst); return; }
            int w = Mathf.Max(16, src.width / 4), h = Mathf.Max(16, src.height / 4);
            var a = RenderTexture.GetTemporary(w, h, 0, src.format);
            var b = RenderTexture.GetTemporary(w, h, 0, src.format);
            a.filterMode = b.filterMode = FilterMode.Bilinear;
            Graphics.Blit(src, a);
            int passes = amount > 0.5f ? 3 : 2;
            for (int i = 0; i < passes; i++) { Graphics.Blit(a, b, mat, 0); Graphics.Blit(b, a, mat, 0); }
            mat.SetTexture("_BlurTex", a);
            mat.SetFloat("_Amount", amount);
            Graphics.Blit(src, dst, mat, 1);
            RenderTexture.ReleaseTemporary(a);
            RenderTexture.ReleaseTemporary(b);
        }
    }
}
