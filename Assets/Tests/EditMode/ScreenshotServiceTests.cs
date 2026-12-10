using ARHunt.UI;
using NUnit.Framework;
using UnityEngine;

namespace ARHunt.Tests
{
    public class ScreenshotServiceTests
    {
        [Test]
        public void HiddenObjectsComeBackExactlyAsTheyWere()
        {
            var a = new GameObject("a");
            var b = new GameObject("b");
            b.SetActive(false);                      // was already hidden: must stay hidden
            var objects = new[] { a, b, null };      // null entries are allowed
            try
            {
                var was = ScreenshotService.HideAll(objects);
                Assert.IsFalse(a.activeSelf);
                Assert.IsFalse(b.activeSelf);

                ScreenshotService.RestoreAll(objects, was);
                Assert.IsTrue(a.activeSelf);
                Assert.IsFalse(b.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
            }
        }

        [Test]
        public void NullListsAreSafe()
        {
            Assert.AreEqual(0, ScreenshotService.HideAll(null).Length);
            Assert.DoesNotThrow(() => ScreenshotService.RestoreAll(null, null));
        }
    }
}
