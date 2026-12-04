using UnityEngine;
using System;
using AtMycelia.HyphaTween;

namespace AtMycelia.Amanita
{
    /// <summary>
    /// Transitions a sprite from its current color to a target color.
    /// An offset can be applied to slide the sprite in while changing color.
    /// </summary>
    [RequireComponent (typeof (SpriteRenderer))]
    public class SpriteFader : MonoBehaviour 
    {
        protected float fadeDuration;
        protected float fadeTimer;
        protected Color startColor;
        protected Color endColor;
        protected Vector2 slideOffset;
        protected Vector3 endPosition;

        protected SpriteRenderer spriteRenderer;

        protected Action onFadeComplete;

        protected virtual void Start()
        {
            spriteRenderer = GetComponent<Renderer>() as SpriteRenderer;
        }

        protected virtual void Update() 
        {
            fadeTimer += Time.deltaTime;
            if (fadeTimer > fadeDuration)
            {
                // Snap to final values
                spriteRenderer.color = endColor;
                if (slideOffset.magnitude > 0)
                {
                    transform.position = endPosition;
                }

                // Remove this component when transition is complete
                Destroy(this);

                if (onFadeComplete != null)
                {
                    onFadeComplete();
                }
            }
            else
            {
                float t = Mathf.SmoothStep(0, 1, fadeTimer / fadeDuration);
                spriteRenderer.color = Color.Lerp(startColor, endColor, t);
                if (slideOffset.magnitude > 0)
                {
                    Vector3 startPosition = endPosition;
                    startPosition.x += slideOffset.x;
                    startPosition.y += slideOffset.y;
                    transform.position = Vector3.Lerp(startPosition, endPosition, t);
                }
            }
        }

        #region Public members

        /// <summary>
        /// Attaches a SpriteFader component to a sprite object to transition its color over time.
        /// </summary>
        public static void FadeSprite(SpriteRenderer spriteRenderer, Color targetColor, float duration,
            Vector2 slideOffset, IGraphicTweenAdapter tweener, Action onComplete = null)
        {
            if (spriteRenderer == null)
            {
                Debug.LogError("Sprite renderer must not be null");
                return;
            }

            // Destroy any existing fader component
            SpriteFader oldSpriteFader = spriteRenderer.GetComponent<SpriteFader>();
            if (oldSpriteFader != null)
            {
                Destroy(oldSpriteFader);
            }

            // Includes the one passed in
            var spriteRenderers = spriteRenderer.GetComponentsInChildren<SpriteRenderer>();

            // Early out if duration is zero
            if (Mathf.Approximately(duration, 0f))
            {
                foreach (SpriteRenderer sr in spriteRenderers)
                {
                    sr.color = targetColor;
                }

                spriteRenderer.color = targetColor;
                onComplete?.Invoke();
                return;
            }

            foreach (SpriteRenderer sr in spriteRenderers)
            {
                if (sr != spriteRenderer)
                {
                    tweener.FadeColor(sr, targetColor, duration);
                }
            }

            // Set up color transition to be applied during update
            tweener.FadeColor(spriteRenderer, targetColor, duration).SetOnComplete(onComplete);
        }

        #endregion
    }
}
