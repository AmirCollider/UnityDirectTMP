// ==========================================
// DirectDisplayTextTests
// The entry point other packages reach by reflection.
//
// Unity DocSnap draws every one of its Editor windows
// through DirectDisplayText.Prepare(string, int), found
// by NAME. The first test below is the one that matters
// most: it fails the moment that signature stops
// existing, which is exactly what 2.1.x did by accident
// - and nothing else noticed, because a lookup that
// finds nothing is not an error.
// ==========================================
using System;
using System.Reflection;
using NUnit.Framework;
using UnityDirectTMP;

namespace UnityDirectTMP.Tests
{
    public class DirectDisplayTextTests
    {
        [Test]
        public void TheReflectionContractHolds()
        {
            Type type = typeof(DirectDisplayText);
            Assert.AreEqual("UnityDirectTMP.DirectDisplayText", type.FullName);

            MethodInfo method = type.GetMethod("Prepare",
                BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(string), typeof(int) }, null);

            Assert.IsNotNull(method, "Prepare(string, int) must stay public and static");
            Assert.AreEqual(typeof(string), method.ReturnType);
        }

        [Test]
        public void LatinComesBackUntouched()
        {
            Assert.AreEqual("Export to HTML", DirectDisplayText.Prepare("Export to HTML"));
            Assert.AreEqual("Export to HTML", DirectDisplayText.Prepare("Export to HTML", DirectDisplayText.AutoDirection));
            Assert.IsNull(DirectDisplayText.Prepare(null, DirectDisplayText.RightToLeft));
            Assert.AreEqual("", DirectDisplayText.Prepare("", DirectDisplayText.RightToLeft));
        }

        [Test]
        public void PersianIsJoinedAndReversed()
        {
            // س ل ا م: seen initial, lam-alef final ligature, meem isolated,
            // drawn left to right as meem, lam-alef, seen.
            Assert.AreEqual("ﻡﻼﺳ", DirectDisplayText.Prepare("سلام", DirectDisplayText.RightToLeft));
        }

        [Test]
        public void ForcedRightToLeftKeepsALeadingEnglishWordAtTheStart()
        {
            // Read right to left, the line STARTS with the English name - so
            // drawn left to right, it is at the right-hand end.
            string drawn = DirectDisplayText.Prepare("Unity DocSnap برای شما", DirectDisplayText.RightToLeft);
            StringAssert.EndsWith("Unity DocSnap", drawn);

            string auto = DirectDisplayText.Prepare("Unity DocSnap برای شما");
            StringAssert.StartsWith("Unity DocSnap", auto);
        }

        [Test]
        public void EveryLineEndingIsKept()
        {
            string drawn = DirectDisplayText.Prepare("سلام\r\nدنیا\nok", DirectDisplayText.RightToLeft);
            Assert.AreEqual(3, drawn.Split('\n').Length);
            Assert.AreEqual(drawn.IndexOf('\n') - 1, drawn.IndexOf('\r'), "the \\r stays in front of its \\n");
        }

        [Test]
        public void RichTextTagsAreLeftAlone()
        {
            string drawn = DirectDisplayText.Prepare("<b>سلام</b>", DirectDisplayText.RightToLeft);
            StringAssert.StartsWith("<b>", drawn);
            StringAssert.EndsWith("</b>", drawn);
        }

        [Test]
        public void NumbersKeepTheirOwnOrder()
        {
            StringAssert.Contains("1.0.5", DirectDisplayText.Prepare("نسخه 1.0.5", DirectDisplayText.RightToLeft));
        }

        [Test]
        public void AnUnknownDirectionIsReadAsAutomatic()
        {
            Assert.AreEqual("abc", DirectDisplayText.Prepare("abc", 7));
        }
    }
}
