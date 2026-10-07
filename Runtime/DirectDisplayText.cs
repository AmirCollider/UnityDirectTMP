// ==========================================
// DirectDisplayText
// Persian and Arabic for text that is not a TextMeshPro
// label: IMGUI, an Editor window, a log line, a tooltip.
//
// THE CONTRACT - read this before renaming anything
// -------------------------------------------------
// Other packages find this class BY NAME, through
// reflection, so that they work with Unity DirectTMP
// when it is installed and without it when it is not:
//
//   UnityDirectTMP.DirectDisplayText.Prepare(string, int) -> string
//
// Unity DocSnap draws all of its own Editor windows
// through it (DocSnapDirectTmp in that package). Rename
// the class, the method or the parameter types and every
// one of those windows goes back to Persian written as a
// row of separate letters running backwards - silently,
// because a reflection lookup that finds nothing is not
// an error. 2.1.x shipped without this class, and that is
// exactly what happened. Add overloads freely; do not
// change this one.
//
// WHAT IT DOES
// ------------
// IMGUI hands every character to the font in the order
// it is stored and joins nothing. So the text is shaped
// here into Unicode presentation forms - which the
// Editor's own fonts, and the operating system's fonts
// it falls back to, all carry - and put in the order it
// is read. Paragraph by paragraph, with every kind of
// line ending, and with rich-text tags left exactly as
// they were (GUIStyle.richText reads them).
//
// A paragraph with no right-to-left letter and nothing to
// shape comes back untouched, so a caller can send every
// string it draws through here.
//
// The result is for DRAWING only. Never compare it, save
// it or feed it back in: the letters have been replaced
// and permuted, and it is a picture of the text rather
// than the text.
//
// Pure C#, no Unity types - it runs in an Editor window,
// a player build and a unit test alike.
// ==========================================
using System.Text;

namespace UnityDirectTMP
{
    /// <summary>
    /// Shapes and reorders right-to-left text for surfaces that do neither
    /// themselves - IMGUI above all. See the file header for the contract.
    /// </summary>
    public static class DirectDisplayText
    {
        /// <summary>The paragraph's direction is read from its first strong letter.</summary>
        public const int AutoDirection = DirectBidi.AutoDirection;

        /// <summary>Every paragraph is laid out left to right.</summary>
        public const int LeftToRight = DirectBidi.LeftToRight;

        /// <summary>
        /// Every paragraph is laid out right to left. What a window whose
        /// language is Persian wants: a Persian line that OPENS with an English
        /// word ("Unity DocSnap ▸ …", a version, a path) would otherwise be
        /// read as an English paragraph and laid out the wrong way round.
        /// </summary>
        public const int RightToLeft = DirectBidi.RightToLeft;

        /// <summary>
        /// The text as it should be drawn: Arabic-script letters joined,
        /// right-to-left runs in reading order, with the paragraph direction
        /// read from each paragraph's own first strong letter.
        /// </summary>
        public static string Prepare(string text) => Prepare(text, AutoDirection);

        /// <summary>
        /// The text as it should be drawn. <paramref name="paragraphDirection"/>
        /// is <see cref="AutoDirection"/>, <see cref="LeftToRight"/> or
        /// <see cref="RightToLeft"/>; anything else is read as automatic.
        /// </summary>
        public static string Prepare(string text, int paragraphDirection)
        {
            if (string.IsNullOrEmpty(text)) { return text; }

            if (paragraphDirection != LeftToRight && paragraphDirection != RightToLeft)
            {
                paragraphDirection = AutoDirection;
            }

            // Nothing to join and nothing right to left: the common case for
            // every string a program draws, and it costs one scan.
            if (paragraphDirection != RightToLeft
                && !DirectJoining.NeedsShaping(text)
                && !DirectBidi.ContainsRightToLeft(text))
            {
                return text;
            }

            // Line by line, keeping each line ending exactly as it was. The
            // reordering works on one paragraph at a time, and a "\r" left on
            // the end of one would be carried to the front of a right-to-left
            // line - Unity's own text fields hand back "\r\n".
            var output = new StringBuilder(text.Length + 8);
            int start = 0;
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c != '\r' && c != '\n') { i++; continue; }

                output.Append(Line(text.Substring(start, i - start), paragraphDirection));
                int ending = c == '\r' && i + 1 < text.Length && text[i + 1] == '\n' ? 2 : 1;
                output.Append(text, i, ending);
                i += ending;
                start = i;
            }
            output.Append(Line(text.Substring(start), paragraphDirection));

            return output.ToString();
        }

        private static string Line(string line, int paragraphDirection)
        {
            if (line.Length == 0) { return line; }
            return DirectRichText.Apply(line, segment =>
                DirectBidi.Reorder(DirectShaper.Shape(segment), paragraphDirection));
        }
    }
}
