using System.Collections;
using NUnit.Framework;
using Traceback.Presentation;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Traceback.Tests
{
    public class NeonTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                Object.DestroyImmediate(_root);
            }
        }

        [Test]
        public void Sprites_HaveStatedSizesBordersAndAreCached()
        {
            AssertSprite(Neon.Rounded, 64, 64, 20f);
            AssertSprite(Neon.RoundedEdge, 64, 64, 20f);
            AssertSprite(Neon.Glow, 128, 128, 60f);
            Sprite gradient = Neon.VerticalGradient;
            Assert.IsNotNull(gradient);
            Assert.AreEqual(4, gradient.texture.width);
            Assert.AreEqual(64, gradient.texture.height);

            Assert.AreSame(Neon.Rounded, Neon.Rounded);
            Assert.AreSame(Neon.RoundedEdge, Neon.RoundedEdge);
            Assert.AreSame(Neon.Glow, Neon.Glow);
            Assert.AreSame(Neon.VerticalGradient, Neon.VerticalGradient);
            Assert.AreSame(Neon.GridTexture, Neon.GridTexture);
            Assert.AreEqual(TextureWrapMode.Repeat, Neon.GridTexture.wrapMode);
        }

        [Test]
        public void Rounded_And_Glow_Alpha()
        {
            Texture2D rounded = Neon.Rounded.texture;
            Assert.Less(rounded.GetPixel(0, 0).a, 0.05f);
            Assert.Greater(rounded.GetPixel(32, 32).a, 0.95f);

            Texture2D glow = Neon.Glow.texture;
            Assert.Greater(glow.GetPixel(64, 64).a, 0.95f);
            Assert.Less(glow.GetPixel(0, 0).a, 0.05f);
        }

        [Test]
        public void Icons_AreDistinctAndVisible()
        {
            var seen = new System.Collections.Generic.HashSet<Sprite>();
            foreach (NeonIcon icon in System.Enum.GetValues(typeof(NeonIcon)))
            {
                Sprite sprite = Neon.Icon(icon);
                Assert.IsNotNull(sprite, icon.ToString());
                Assert.IsTrue(seen.Add(sprite), "duplicate sprite for " + icon);
                Assert.AreSame(sprite, Neon.Icon(icon));

                Color[] pixels = sprite.texture.GetPixels();
                int solid = 0;
                foreach (Color c in pixels)
                {
                    if (c.a > 0.5f)
                    {
                        solid++;
                    }
                }

                Assert.GreaterOrEqual(solid, pixels.Length * 0.05f, icon + " is too sparse");
            }
        }

        [Test]
        public void Panel_And_AddGlow_BuildHierarchy()
        {
            RectTransform parent = MakeParent();
            Image fill = Neon.Panel("Card", parent, Theme.PanelAlt, Theme.Edge);
            Assert.AreEqual("Card", fill.name);
            Assert.AreSame(Neon.Rounded, fill.sprite);
            Assert.AreEqual(Image.Type.Sliced, fill.type);

            Transform edge = fill.transform.Find("Edge");
            Assert.IsNotNull(edge);
            Image edgeImage = edge.GetComponent<Image>();
            Assert.AreSame(Neon.RoundedEdge, edgeImage.sprite);
            Assert.IsFalse(edgeImage.raycastTarget);
            Assert.AreEqual(Theme.Edge, edgeImage.color);

            Image glow = Neon.AddGlow(fill.rectTransform, Theme.Cyan, 24f);
            Assert.AreEqual("Glow", glow.name);
            Assert.AreSame(Neon.Glow, glow.sprite);
            Assert.AreSame(parent, glow.transform.parent);
            Assert.AreEqual(fill.transform.GetSiblingIndex() - 1, glow.transform.GetSiblingIndex());
            Assert.IsFalse(glow.raycastTarget);
            Assert.IsTrue(glow.GetComponent<LayoutElement>().ignoreLayout);
        }

        [Test]
        public void Backdrop_AddsTwoFirstChildren()
        {
            RectTransform parent = MakeParent();
            Ui.Rect("Existing", parent);
            Neon.Backdrop(parent);
            Assert.AreEqual(3, parent.childCount);
            Assert.AreEqual("Backdrop", parent.GetChild(0).name);
            Assert.AreEqual("Grid", parent.GetChild(1).name);
            Assert.AreEqual("Existing", parent.GetChild(2).name);
            Assert.IsFalse(parent.GetChild(0).GetComponent<Image>().raycastTarget);
            Assert.IsFalse(parent.GetChild(1).GetComponent<RawImage>().raycastTarget);
        }

        [UnityTest]
        public IEnumerator Backdrop_GridTilesFollowSize()
        {
            RectTransform parent = MakeParent();
            parent.sizeDelta = new Vector2(640f, 320f);
            Neon.Backdrop(parent);
            yield return null;
            RawImage grid = parent.GetChild(1).GetComponent<RawImage>();
            Assert.AreEqual(10f, grid.uvRect.width, 0.001f);
            Assert.AreEqual(5f, grid.uvRect.height, 0.001f);
        }

        private RectTransform MakeParent()
        {
            _root = new GameObject("NeonTestRoot", typeof(RectTransform), typeof(Canvas));
            return (RectTransform)_root.transform;
        }

        private static void AssertSprite(Sprite sprite, int width, int height, float border)
        {
            Assert.IsNotNull(sprite);
            Assert.AreEqual(width, sprite.texture.width);
            Assert.AreEqual(height, sprite.texture.height);
            Assert.AreEqual(new Vector4(border, border, border, border), sprite.border);
            Assert.AreEqual(FilterMode.Bilinear, sprite.texture.filterMode);
            Assert.AreEqual(TextureWrapMode.Clamp, sprite.texture.wrapMode);
        }
    }
}
