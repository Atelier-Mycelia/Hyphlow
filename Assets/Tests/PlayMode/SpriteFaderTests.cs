using System;
using System.Collections.Generic;
using AtMycelia.Amanita;
using AtMycelia.HyphaTween;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests
{
    /// <summary>
    /// Covers SpriteFader fading a sprite along with the sprites under it, as with a
    /// portrait made of several parts.
    /// </summary>
    public class SpriteFaderTests
    {
        private SpriteRenderer _parent, _child, _grandchild;

        [SetUp]
        public void SetUp()
        {
            _parent = CreateSprite("SpriteFaderTests_Parent", null);
            _child = CreateSprite("Child", _parent.transform);
            _grandchild = CreateSprite("Grandchild", _child.transform);
        }

        private static SpriteRenderer CreateSprite(string name, Transform parent)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent);
            return holder.AddComponent<SpriteRenderer>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_parent.gameObject);
        }

        [Test]
        public void FadeSprite_TweensEverySpriteOnce()
        {
            var tweener = new RecordingTweener();

            SpriteFader.FadeSprite(_parent, Color.red, 1f, Vector2.zero, tweener);

            CollectionAssert.AreEquivalent(new[] { _parent, _child, _grandchild }, tweener.Faded);
        }

        [Test]
        public void FadeSprite_WithoutDuration_ColorsEverySpriteRightAway()
        {
            bool completed = false;

            SpriteFader.FadeSprite(_parent, Color.red, 0f, Vector2.zero, new RecordingTweener(),
                () => completed = true);

            Assert.AreEqual(Color.red, _parent.color);
            Assert.AreEqual(Color.red, _child.color);
            Assert.AreEqual(Color.red, _grandchild.color);
            Assert.IsTrue(completed);
        }

        private class RecordingTweener : IGraphicTweenAdapter
        {
            public readonly List<SpriteRenderer> Faded = new List<SpriteRenderer>();

            public ITweenHandle FadeColor(SpriteRenderer target, Color endVal, float duration)
            {
                Faded.Add(target);
                return new DummyHandle();
            }

            public ITweenHandle FadeColor(Graphic target, Color endVal, float duration) => null;
            public ITweenHandle FadeOpacity(Graphic target, float endVal, float duration) => null;
            public ITweenHandle FadeOpacity(SpriteRenderer target, float endVal, float duration) => null;
            public ITweenHandle FadeOpacity(CanvasGroup target, float endVal, float duration) => null;
            public ITweenHandle ShiftFillTo(Image target, float endVal, float duration) => null;
        }

        private class DummyHandle : ITweenHandle
        {
            public void Kill() { }
            public bool IsPlaying => false;
            public ITweenHandle SetOnComplete(Action onComplete) => this;
        }
    }
}
