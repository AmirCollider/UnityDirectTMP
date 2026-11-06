// ==========================================
// DirectRichText
// Keeps <b>, <color=#fff>, <sprite> and the rest on the
// words they were written around.
//
// A rich-text tag is Latin text sitting inside what may
// be a right-to-left line. Reordering the line as one
// string turns <b> into >b<, and TextMeshPro then draws
// the tag instead of obeying it.
//
// Up to 2.1.15 the line was cut at its tags and every
// stretch between two tags was shaped and reordered on
// its own. That kept the tags intact and put the
// stretches down in TYPED order, left to right - so in
// "سلام <b>دنیا</b>" the bold word landed on the wrong
// side of the plain one, "<color=yellow>۱۰۰</color> سکه"
// printed its number last, a sprite stayed at the left
// edge of a right-to-left line, and a letter coloured on
// its own stopped joining the rest of its word. On a
// label that wraps it was worse: whole lines were
// reordered with their tags still inside them, and <b>
// came out as a visible "<b/>".
//
// Now the text is read the way TextMeshPro reads it:
//
//   * the letters are one text. Shaping sees the whole
//     sentence, so a word joins across a colour change,
//     and reordering sees the whole paragraph, so every
//     word lands where a reader expects it;
//
//   * a span tag (<b>, <color>, <size>, <link>...) is a
//     STYLE, worn by the characters between it and its
//     closing tag. After reordering, each character
//     still wears exactly what it wore before, and the
//     tags are written back around every run of
//     characters that share a style - opened and closed
//     in nesting order, so the result is valid markup
//     even where one span ends up in two places;
//
//   * a sprite, <space> or <pos>, and anything else this
//     does not know as a span, is an OBJECT: one
//     neutral character that moves with its neighbours
//     and is written back exactly as it was typed;
//
//   * <br> and <page> end a paragraph, as a line break
//     does, and line endings of every kind are kept;
//
//   * inside <noparse> nothing is a tag.
//
// Nothing inside a tag is ever shaped, reordered or
// otherwise touched, and text with no tags in it goes
// the same way it always went.
// ==========================================
using System.Collections.Generic;
using System.Text;

namespace UnityDirectTMP
{
    /// <summary>
    /// TextMeshPro's rich-text tags, kept out of shaping and reordering and
    /// kept on the characters they were written around.
    /// </summary>
    public static class DirectRichText
    {
        /// <summary>How a stretch of tag-free text should be transformed.</summary>
        public delegate string Transform(string segment);

        /// <summary>True when the text has something that looks like a tag in it.</summary>
        public static bool HasTags(string text)
        {
            if (string.IsNullOrEmpty(text)) { return false; }

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '<' && CloseOf(text, i) > i) { return true; }
            }
            return false;
        }

        /// <summary>
        /// Applies <paramref name="transform"/> to every stretch of text that
        /// is not inside a tag, and leaves the tags alone.
        /// </summary>
        public static string Apply(string text, Transform transform)
        {
            if (string.IsNullOrEmpty(text) || transform == null) { return text; }
            if (!HasTags(text)) { return transform(text); }

            var output = new StringBuilder(text.Length);
            int segment = 0;

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != '<') { continue; }

                int close = CloseOf(text, i);
                if (close <= i) { continue; }

                if (i > segment) { output.Append(transform(text.Substring(segment, i - segment))); }

                output.Append(text, i, close - i + 1);

                i = close;
                segment = close + 1;
            }

            if (segment < text.Length) { output.Append(transform(text.Substring(segment))); }

            return output.ToString();
        }

        // ==========================================
        // Rich text as one text
        // ==========================================

        /// <summary>
        /// Shapes tag-free text, filling <paramref name="sourceIndices"/> (when it is not null)
        /// with the index in the input that each output character came from.
        /// <see cref="DirectShaper.Shape(string, List{int})"/> is one.
        /// </summary>
        public delegate string Shaper(string text, List<int> sourceIndices);

        /// <summary>
        /// Shapes the letters of <paramref name="text"/> as one text - so a word joins across a
        /// colour change - and leaves every tag where it was. The result is still in typed
        /// order: this is what a line is measured in before it is reordered.
        /// </summary>
        public static string Shape(string text, Shaper shape)
        {
            if (string.IsNullOrEmpty(text) || shape == null) { return text; }
            if (!HasTags(text)) { return shape(text, null); }

            Parsed parsed = Parse(text);
            var map = new List<int>(parsed.Plain.Length);
            string shaped = shape(parsed.Plain.ToString(), map);
            if (shaped == null || map.Count != shaped.Length) { return Apply(text, segment => shape(segment, null)); }

            var output = new StringBuilder(text.Length + 8);
            int next = 0;
            int at = 0;
            while (at < text.Length)
            {
                int close = parsed.TagEnd[at];
                if (close >= at)
                {
                    output.Append(text, at, close - at + 1);
                    int tag = parsed.TagAt[at];
                    if (tag >= 0 && parsed.Tags[tag].Kind != TagKind.Open && parsed.Tags[tag].Kind != TagKind.Close)
                    {
                        // The object's stand-in went through the shaper; it is not printed.
                        int plain = parsed.PlainAt[at];
                        while (next < map.Count && map[next] <= plain) { next++; }
                    }
                    at = close + 1;
                    continue;
                }

                int index = parsed.PlainAt[at];
                while (next < map.Count && map[next] <= index)
                {
                    if (map[next] == index) { output.Append(shaped[next]); }
                    next++;
                }
                at++;
            }

            return output.ToString();
        }

        /// <summary>
        /// Puts already-shaped text in the order it is read in, one paragraph at a time, with
        /// every tag still around the characters it was written around.
        /// <paramref name="paragraphDirection"/> is one of the <see cref="DirectBidi"/>
        /// direction constants.
        /// </summary>
        public static string Reorder(string text, int paragraphDirection)
            => ReorderLines(text, null, paragraphDirection, false);

        /// <summary>
        /// Shapes and reorders: what a label draws, and what IMGUI draws.
        /// </summary>
        public static string Prepare(string text, Shaper shape, int paragraphDirection)
        {
            if (string.IsNullOrEmpty(text)) { return text; }
            return Reorder(Shape(text, shape), paragraphDirection);
        }

        /// <summary>
        /// <see cref="Reorder(string, int)"/> for text that is already broken into display
        /// lines. <paramref name="lineStarts"/> are the indices in <paramref name="text"/> where
        /// TextMeshPro starts a new line inside a paragraph; each one becomes a '\n'. Every
        /// paragraph is resolved once and each of its lines is reordered on its own, which is
        /// what UAX #9 asks for. With <paramref name="dropHanging"/>, the whitespace a line
        /// broke after is left off it (it was never counted in the line's width).
        /// </summary>
        internal static string ReorderLines(string text, IList<int> lineStarts, int paragraphDirection, bool dropHanging)
        {
            if (string.IsNullOrEmpty(text)) { return text; }

            Parsed parsed = Parse(text);
            string plain = parsed.Plain.ToString();
            int length = plain.Length;

            // The line starts, as positions in the plain text, in order.
            var starts = new List<int>();
            if (lineStarts != null)
            {
                for (int i = 0; i < lineStarts.Count; i++)
                {
                    int at = lineStarts[i];
                    if (at <= 0 || at > text.Length) { continue; }
                    int plainAt = parsed.PlainAt[at];
                    if (starts.Count == 0 || plainAt >= starts[starts.Count - 1]) { starts.Add(plainAt); }
                }
            }

            var output = new StringBuilder(text.Length + 16);
            var emitted = new List<int>();
            var visualFrom = new List<int>();
            var paragraph = new StringBuilder();
            var paragraphFrom = new List<int>();
            var paragraphStarts = new List<int>();
            int nextStart = 0;
            int position = 0;

            while (true)
            {
                int end = position;
                while (end < length && !EndsParagraph(parsed, plain, end)) { end++; }

                // The paragraph's own text, line by line, without what hangs off each line.
                paragraph.Length = 0;
                paragraphFrom.Clear();
                paragraphStarts.Clear();
                while (nextStart < starts.Count && starts[nextStart] <= position) { nextStart++; }
                int lineStart = position;
                while (true)
                {
                    int lineEnd = end;
                    bool more = nextStart < starts.Count && starts[nextStart] < end;
                    if (more) { lineEnd = starts[nextStart]; }

                    int keep = lineEnd;
                    if (dropHanging)
                    {
                        while (keep > lineStart && Hangs(plain[keep - 1]) && parsed.TagOf[keep - 1] < 0) { keep--; }
                    }
                    for (int i = lineStart; i < keep; i++)
                    {
                        paragraph.Append(plain[i]);
                        paragraphFrom.Add(i);
                    }

                    if (!more) { break; }
                    paragraphStarts.Add(paragraph.Length);
                    lineStart = lineEnd;
                    nextStart++;
                    while (nextStart < starts.Count && starts[nextStart] == lineStart)
                    {
                        // Two breaks at one place: an empty line between them.
                        paragraphStarts.Add(paragraph.Length);
                        nextStart++;
                    }
                }

                string visual = DirectBidi.ReorderLines(paragraph.ToString(), paragraphDirection, paragraphStarts, visualFrom);
                for (int j = 0; j < visual.Length; j++)
                {
                    int source = visualFrom[j];
                    if (source < 0) { output.Append('\n'); continue; }

                    int index = paragraphFrom[source];
                    Become(output, emitted, parsed, parsed.StyleOf[index]);
                    int tag = parsed.TagOf[index];
                    if (tag >= 0) { output.Append(parsed.Tags[tag].Text); }
                    else { output.Append(visual[j]); }
                }

                if (end >= length) { break; }

                // The paragraph's ending, exactly as it was typed, wearing what
                // it wore: a line break inside <size> is a line of that size.
                Become(output, emitted, parsed, parsed.StyleOf[end]);
                int ending = parsed.TagOf[end];
                if (ending >= 0)
                {
                    output.Append(parsed.Tags[ending].Text);
                    position = end + 1;
                }
                else if (plain[end] == '\r' && end + 1 < length && plain[end + 1] == '\n' && parsed.TagOf[end + 1] < 0)
                {
                    output.Append("\r\n");
                    position = end + 2;
                }
                else
                {
                    output.Append(plain[end]);
                    position = end + 1;
                }
            }

            Become(output, emitted, parsed, parsed.EndStyle);
            return output.ToString();
        }

        // Whitespace that hangs off the end of a line for free, and is
        // therefore whitespace a line can be measured as though it did not
        // have. A no-break space is deliberately not on the list: it is there
        // to stop precisely this, and no line is broken after one.
        private static bool Hangs(char c)
        {
            return c == ' '
                || c == '\t'
                || (c >= ' ' && c <= ' ')
                || c == ' '
                || c == '　';
        }

        private static bool EndsParagraph(Parsed parsed, string plain, int index)
        {
            int tag = parsed.TagOf[index];
            if (tag >= 0) { return parsed.Tags[tag].Kind == TagKind.Break; }
            char c = plain[index];
            return c == '\n' || c == '\r';
        }

        // Closes what the next character does not wear, outermost last, and
        // opens what it wears that is not open yet.
        private static void Become(StringBuilder output, List<int> emitted, Parsed parsed, int[] style)
        {
            int same = 0;
            while (same < emitted.Count && same < style.Length && emitted[same] == style[same]) { same++; }

            for (int i = emitted.Count - 1; i >= same; i--)
            {
                Tag open = parsed.Tags[emitted[i]];
                output.Append(open.Partner >= 0 ? parsed.Tags[open.Partner].Text : "</" + open.Name + ">");
            }
            if (emitted.Count > same) { emitted.RemoveRange(same, emitted.Count - same); }

            for (int i = same; i < style.Length; i++)
            {
                output.Append(parsed.Tags[style[i]].Text);
                emitted.Add(style[i]);
            }
        }

        // ==========================================
        // Reading the tags
        // ==========================================
        private enum TagKind { Open, Close, Object, Break }

        private sealed class Tag
        {
            public string Text;
            public string Name;
            public TagKind Kind;
            public int Partner = -1;
        }

        private sealed class Parsed
        {
            public readonly StringBuilder Plain = new StringBuilder();
            public readonly List<int[]> StyleOf = new List<int[]>();
            public readonly List<int> TagOf = new List<int>();
            public readonly List<Tag> Tags = new List<Tag>();
            public int[] EndStyle = NoStyle;
            public int[] PlainAt;
            public int[] TagEnd;
            public int[] TagAt;
        }

        private static readonly int[] NoStyle = new int[0];

        // The tags TextMeshPro applies to a run of characters until they are
        // closed - every one of them has a closing form TextMeshPro reads,
        // which matters, because a span that reordering splits in two is
        // closed and opened again. Only these are ever written more than
        // once: anything else (<alpha>, which has no closing tag, included)
        // is kept as the single object it was typed as.
        private static readonly HashSet<string> SpanTags = new HashSet<string>
        {
            "b", "i", "u", "s", "color", "size", "font", "font-weight", "material",
            "gradient", "mark", "link", "style", "sup", "sub", "voffset", "rotate", "cspace",
            "mspace", "nobr", "noparse", "lowercase", "uppercase", "allcaps", "smallcaps",
            "indent", "line-indent", "line-height", "margin", "width", "align"
        };

        // The stand-in an object or a break is shaped and reordered as: a
        // neutral that joins nothing.
        private const char ObjectMark = '￼';

        private static Parsed Parse(string text)
        {
            var parsed = new Parsed
            {
                PlainAt = new int[text.Length + 1],
                TagEnd = new int[text.Length],
                TagAt = new int[text.Length]
            };
            var open = new List<int>();
            int[] style = NoStyle;
            bool literal = false;

            int at = 0;
            while (at < text.Length)
            {
                parsed.TagEnd[at] = -1;
                parsed.TagAt[at] = -1;
                parsed.PlainAt[at] = parsed.Plain.Length;

                int close = text[at] == '<' ? CloseOf(text, at) : -1;
                if (close > at)
                {
                    string raw = text.Substring(at, close - at + 1);
                    bool closing;
                    bool selfClosing;
                    string name = NameOf(raw, out closing, out selfClosing);

                    if (!literal || (closing && name == "noparse"))
                    {
                        var tag = new Tag { Text = raw, Name = name };
                        int id = parsed.Tags.Count;
                        parsed.Tags.Add(tag);

                        bool span = SpanTags.Contains(name) && !selfClosing;
                        int opened = -1;
                        if (span && closing)
                        {
                            for (int i = open.Count - 1; i >= 0; i--)
                            {
                                if (parsed.Tags[open[i]].Name == name) { opened = i; break; }
                            }
                        }

                        if (span && !closing)
                        {
                            tag.Kind = TagKind.Open;
                            open.Add(id);
                            style = open.ToArray();
                            if (name == "noparse") { literal = true; }
                        }
                        else if (opened >= 0)
                        {
                            tag.Kind = TagKind.Close;
                            parsed.Tags[open[opened]].Partner = id;
                            open.RemoveAt(opened);
                            style = open.ToArray();
                            if (name == "noparse") { literal = false; }
                        }
                        else
                        {
                            tag.Kind = !closing && (name == "br" || name == "page") ? TagKind.Break : TagKind.Object;
                            AddPlain(parsed, ObjectMark, style, id);
                        }

                        parsed.TagEnd[at] = close;
                        parsed.TagAt[at] = id;
                        for (int i = at + 1; i <= close; i++)
                        {
                            parsed.TagEnd[i] = -1;
                            parsed.TagAt[i] = -1;
                            parsed.PlainAt[i] = parsed.Plain.Length;
                        }
                        at = close + 1;
                        continue;
                    }
                }

                AddPlain(parsed, text[at], style, -1);
                at++;
            }

            parsed.PlainAt[text.Length] = parsed.Plain.Length;
            parsed.EndStyle = style;
            return parsed;
        }

        private static void AddPlain(Parsed parsed, char c, int[] style, int tag)
        {
            parsed.Plain.Append(c);
            parsed.StyleOf.Add(style);
            parsed.TagOf.Add(tag);
        }

        // "<color=#fff>" is color, "</B>" is a closing b, "<#40ff80>" is the
        // shorthand for a colour, "<br/>" closes itself.
        private static string NameOf(string tag, out bool closing, out bool selfClosing)
        {
            int start = 1;
            int end = tag.Length - 1;
            closing = start < end && tag[start] == '/';
            if (closing) { start++; }
            selfClosing = end - 1 >= start && tag[end - 1] == '/';

            if (start < end && tag[start] == '#') { return "color"; }

            int stop = start;
            while (stop < end)
            {
                char c = tag[stop];
                if (c == '=' || c == ' ' || c == '"' || c == '\'' || c == '/' || c == '>') { break; }
                stop++;
            }
            return tag.Substring(start, stop - start).ToLowerInvariant();
        }

        // Where the tag opened at `open` ends, or -1 when it never does.
        //
        // A lone '<' is ordinary text - "a < b" is a comparison, not a broken
        // tag - and a '<' with no '>' after it on the same line is the same
        // thing. Both have to survive untouched, so an unterminated tag is not
        // a tag.
        private static int CloseOf(string text, int open)
        {
            if (open < 0 || open >= text.Length || text[open] != '<') { return -1; }

            for (int i = open + 1; i < text.Length; i++)
            {
                if (text[i] == '\n') { return -1; }
                if (text[i] == '<') { return -1; }
                if (text[i] == '>') { return i == open + 1 ? -1 : i; }
            }
            return -1;
        }
    }
}
