// ==========================================
// DirectRichTextTests
// Tags, emoji and wrapped lines in right-to-left text.
//
// Every test here is a sentence that came out wrong
// before 2.2.0. The tags ones all have the same shape:
// the words were right, the ORDER of the words was
// not, because each stretch between two tags was put
// in reading order on its own and the stretches were
// then laid down in typed order, left to right.
//
// The expected strings are built from the same
// shaper, so they say only what reordering did:
// which word ended up where, and which tag went with
// it. Visual order runs left to right - a Persian
// reader starts at the END of each of these strings.
// ==========================================
using NUnit.Framework;
using UnityDirectTMP;

namespace UnityDirectTMP.Tests
{
    public class DirectRichTextOrderTests
    {
        private static string Drawn(string text, int direction = DirectBidi.AutoDirection)
            => DirectRichText.Prepare(text, DirectShaper.Shape, direction);

        // A right-to-left word as it is drawn: joined, then reversed.
        internal static string Rtl(string word)
        {
            char[] shaped = DirectShaper.Shape(word).ToCharArray();
            System.Array.Reverse(shaped);
            return new string(shaped);
        }

        [Test]
        public void ABoldWordStaysWhereItIsRead()
        {
            Assert.AreEqual("<b>" + Rtl("دنیا") + "</b> " + Rtl("سلام"), Drawn("سلام <b>دنیا</b>"));
        }

        [Test]
        public void AColouredNumberIsReadFirst()
        {
            Assert.AreEqual(
                "!" + Rtl("گرفتی") + " " + Rtl("سکه") + " <color=red>۱۰۰</color>",
                Drawn("<color=red>۱۰۰</color> سکه گرفتی!"));
        }

        [Test]
        public void ASpriteMovesWithItsNeighbours()
        {
            Assert.AreEqual(Rtl("سکه") + " ۵۰ <sprite=0>", Drawn("<sprite=0> ۵۰ سکه"));
        }

        [Test]
        public void AWordJoinsAcrossAColourChange()
        {
            // One letter coloured on its own is still the first letter of its word.
            string word = DirectShaper.Shape("سلام");
            Assert.AreEqual(
                "<color=red>" + word.Substring(0, 1) + "</color>" + word.Substring(1),
                DirectRichText.Shape("<color=red>س</color>لام", DirectShaper.Shape));
        }

        [Test]
        public void ASpanThatReorderingSplitsIsClosedAndOpenedAgain()
        {
            // In a left-to-right line the Persian run is reversed together with the word after
            // it, so the bold letters end up in two places - and each place is bold.
            Assert.AreEqual(
                "x <b>abc </b>" + Rtl("دنیا") + " <b>" + Rtl("سلام") + "</b>",
                Drawn("x <b>abc سلام</b> دنیا"));
        }

        [Test]
        public void ATagLeftOpenStaysOpen()
        {
            Assert.AreEqual("<color=red>" + Rtl("سلام"), Drawn("<color=red>سلام"));
        }

        [Test]
        public void TheClosingTagIsTheOneThatWasTyped()
        {
            Assert.AreEqual("<B>" + Rtl("سلام") + "</B>", Drawn("<B>سلام</B>"));
        }

        [Test]
        public void InsideNoparseATagIsText()
        {
            // As text, the '<' between the two letters stops them joining.
            Assert.AreEqual(
                "<noparse>" + DirectShaper.Shape("س<b>ل") + "</noparse>",
                DirectRichText.Shape("<noparse>س<b>ل</noparse>", DirectShaper.Shape));
        }

        [Test]
        public void ABreakTagEndsAParagraph()
        {
            // Each side gets its own direction, as a typed line break would give it.
            Assert.AreEqual(
                "Hello world<br>" + Rtl("دنیا") + " " + Rtl("سلام"),
                Drawn("Hello world<br>سلام دنیا"));
        }

        [Test]
        public void EveryLineEndingIsKeptWhereItWas()
        {
            Assert.AreEqual(
                Rtl("سلام") + "\r\n" + Rtl("دنیا") + "\rx\ny",
                Drawn("سلام\r\nدنیا\rx\ny"));
        }

        [Test]
        public void ASpanCrossingALineBreakIsCarriedOver()
        {
            Assert.AreEqual(
                "<b>" + Rtl("سلام") + "\n</b>x <b>" + Rtl("دنیا") + "</b>",
                Drawn("<b>سلام\nدنیا</b> x"));
        }

        [Test]
        public void TextWithoutTagsIsWhatItAlwaysWas()
        {
            const string text = "سلام دنیا، این یک test است (۱۲۳)";
            Assert.AreEqual(DirectBidi.Reorder(DirectShaper.Shape(text)), Drawn(text));
        }

        [Test]
        public void AnAngleBracketThatIsNotATagIsLeftAlone()
        {
            Assert.AreEqual("a < b", DirectRichText.Shape("a < b", DirectShaper.Shape));
            Assert.IsFalse(DirectRichText.HasTags("a < b"));
        }
    }

    // ==========================================
    // Wrapped lines: one paragraph, several lines.
    // ==========================================
    public class DirectRichTextLineTests
    {
        private static string Rtl(string word) => DirectRichTextOrderTests.Rtl(word);

        [Test]
        public void AWrappedLineKeepsTheDirectionOfItsParagraph()
        {
            // Line two starts with an English word, and it is still a line of a Persian paragraph.
            string shaped = DirectRichText.Shape("سلام دنیا TextMeshPro لازم است", DirectShaper.Shape);
            string drawn = DirectRichText.ReorderLines(shaped, new[] { shaped.IndexOf("TextMeshPro", System.StringComparison.Ordinal) }, DirectBidi.AutoDirection, true);

            string[] lines = drawn.Split('\n');
            Assert.AreEqual(2, lines.Length);
            Assert.AreEqual(Rtl("دنیا") + " " + Rtl("سلام"), lines[0], "the space the line broke after is left off it");
            Assert.AreEqual(Rtl("است") + " " + Rtl("لازم") + " TextMeshPro", lines[1]);
        }

        [Test]
        public void TagsAreCarriedFromLineToLine()
        {
            string shaped = DirectRichText.Shape("<b>سلام دنیا</b> خوب", DirectShaper.Shape);
            string drawn = DirectRichText.ReorderLines(shaped, new[] { shaped.IndexOf(' ') + 1 }, DirectBidi.AutoDirection, true);

            Assert.AreEqual("<b>" + Rtl("سلام") + "\n</b>" + Rtl("خوب") + " <b>" + Rtl("دنیا") + "</b>", drawn);
        }

        [Test]
        public void ALineOfNothingButSpaceIsStillALine()
        {
            string drawn = DirectRichText.ReorderLines("سلام   دنیا", new[] { 5, 7 }, DirectBidi.AutoDirection, true);
            Assert.AreEqual(3, drawn.Split('\n').Length);
        }

        [Test]
        public void TheBidiLinesAreResolvedAsOneParagraph()
        {
            // The full stop ends the Persian sentence on line one even though line two starts in
            // English: it belongs to the paragraph, so it goes to the paragraph's end (the left).
            string drawn = DirectBidi.ReorderLines("سلام. Unity", DirectBidi.AutoDirection, new[] { 6 }, null);
            Assert.AreEqual(".مالس\nUnity", drawn.Replace(" ", string.Empty));
        }
    }

    // ==========================================
    // Above U+FFFF.
    // ==========================================
    public class DirectBidiAstralTests
    {
        private static string Rtl(string word) => DirectRichTextOrderTests.Rtl(word);

        [Test]
        public void AnEmojiDoesNotDecideTheDirection()
        {
            Assert.IsTrue(DirectBidi.IsRightToLeftParagraph("\U0001F600 سلام"));
        }

        [Test]
        public void AnEmojiAtTheStartOfAPersianLineIsReadFirst()
        {
            Assert.AreEqual(Rtl("سلام") + " \U0001F600", DirectBidi.Reorder(DirectShaper.Shape("\U0001F600 سلام")));
        }

        [Test]
        public void EmojiInsideAPersianSentenceKeepTheirTypedOrder()
        {
            // A right-to-left reader meets the first one first, so it is the one further right.
            string drawn = DirectBidi.Reorder("سلام \U0001F600\U0001F389 دنیا");
            Assert.Less(
                drawn.IndexOf("\U0001F389", System.StringComparison.Ordinal),
                drawn.IndexOf("\U0001F600", System.StringComparison.Ordinal));
        }

        [Test]
        public void ASurrogatePairIsNeverTornApart()
        {
            Assert.AreEqual("\U0001F389\U0001F600", DirectBidi.Reorder("\U0001F600\U0001F389", DirectBidi.RightToLeft));
        }

        [Test]
        public void AstralScriptsGetTheirOwnDirection()
        {
            Assert.IsTrue(DirectBidi.ContainsRightToLeft("\U0001E900\U0001E901"), "Adlam is right to left");
            Assert.IsFalse(DirectBidi.ContainsRightToLeft("\U00020000"), "CJK Extension B is not");
        }

        [Test]
        public void ABracketPairAgreesWithItself()
        {
            // UAX #9 rule N0. Before it, the closing bracket took the side of the Latin word
            // inside and the opening one the side of the Persian outside, and "(abc)" fell apart.
            Assert.AreEqual("۱۲ (abc) مالس", DirectBidi.Reorder("سلام (abc) ۱۲", DirectBidi.RightToLeft));
        }
    }
}
