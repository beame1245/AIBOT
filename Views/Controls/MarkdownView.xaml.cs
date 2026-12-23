using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace DeepDesktopAI.Views.Controls;

public partial class MarkdownView : UserControl
{
    public static readonly DependencyProperty MarkdownProperty = DependencyProperty.Register(
        nameof(Markdown), typeof(string), typeof(MarkdownView), new PropertyMetadata("", OnMarkdownChanged));
    public string Markdown { get => (string)GetValue(MarkdownProperty); set => SetValue(MarkdownProperty, value); }

    public MarkdownView() => InitializeComponent();
    private static void OnMarkdownChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((MarkdownView)d).Render(e.NewValue as string ?? "");

    private void Render(string source)
    {
        var doc = new FlowDocument { PagePadding = new Thickness(0), FontFamily = new System.Windows.Media.FontFamily("Segoe UI"), FontSize = 14,
            Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(229, 231, 235)), Background = System.Windows.Media.Brushes.Transparent };
        string[] lines = source.Replace("\r\n", "\n").Split('\n');
        bool inCode = false; var code = new List<string>(); var paragraph = new List<string>();
        void FlushParagraph()
        {
            if (paragraph.Count == 0) return;
            var p = new Paragraph { Margin = new Thickness(0, 2, 0, 8), LineHeight = 21 };
            AddInline(p, string.Join(" ", paragraph)); doc.Blocks.Add(p); paragraph.Clear();
        }
        void FlushCode()
        {
            if (code.Count == 0) return;
            var text = string.Join(Environment.NewLine, code);
            var box = new TextBox { Text = text, IsReadOnly = true, TextWrapping = TextWrapping.NoWrap, FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                FontSize = 12, Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(226, 232, 240)), Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(11, 18, 32)),
                BorderThickness = new Thickness(0), Padding = new Thickness(10), HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = 260 };
            doc.Blocks.Add(new BlockUIContainer(new Border { Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(11,18,32)), CornerRadius = new CornerRadius(7),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(55,65,81)), BorderThickness = new Thickness(1), Margin = new Thickness(0,4,0,10), Child = box }));
            code.Clear();
        }
        foreach (var line in lines)
        {
            if (line.TrimStart().StartsWith(new string((char)96, 3)))
            {
                if (inCode) { FlushCode(); inCode = false; } else { FlushParagraph(); inCode = true; }
                continue;
            }
            if (inCode) { code.Add(line); continue; }
            if (string.IsNullOrWhiteSpace(line)) { FlushParagraph(); continue; }
            string trimmed = line.TrimStart();
            int hashes = trimmed.TakeWhile(c => c == '#').Count();
            if (hashes is >= 1 and <= 4 && trimmed.Length > hashes && trimmed[hashes] == ' ')
            {
                FlushParagraph(); var h = new Paragraph { FontSize = hashes == 1 ? 21 : hashes == 2 ? 18 : 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 5) };
                AddInline(h, trimmed[(hashes + 1)..]); doc.Blocks.Add(h); continue;
            }
            if (trimmed.StartsWith("> "))
            {
                FlushParagraph(); var q = new Paragraph { Margin = new Thickness(8, 3, 0, 7), Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(156,163,175)) };
                AddInline(q, trimmed[2..]); doc.Blocks.Add(q); continue;
            }
            if (trimmed.StartsWith("- ") || trimmed.StartsWith("* ") || Regex.IsMatch(trimmed, @"^\d+\. "))
            {
                FlushParagraph(); var p = new Paragraph { Margin = new Thickness(10, 1, 0, 4) };
                AddInline(p, "• " + Regex.Replace(trimmed, @"^(?:[-*]|\d+\.)\s+", "")); doc.Blocks.Add(p); continue;
            }
            paragraph.Add(line.Trim());
        }
        if (inCode) FlushCode();
        FlushParagraph();
        if (doc.Blocks.Count == 0) doc.Blocks.Add(new Paragraph(new Run(" ")));
        Viewer.Document = doc;
    }

    private static void AddInline(Paragraph paragraph, string text)
    {
        var pattern = new Regex(@"(\*\*.+?\*\*|\*[^*]+\*)");
        int position = 0;
        foreach (Match match in pattern.Matches(text))
        {
            if (match.Index > position) paragraph.Inlines.Add(new Run(text[position..match.Index]));
            string value = match.Value;
            if (value.StartsWith("**")) paragraph.Inlines.Add(new Bold(new Run(value[2..^2])));
            else paragraph.Inlines.Add(new Italic(new Run(value[1..^1])));
            position = match.Index + match.Length;
        }
        if (position < text.Length) paragraph.Inlines.Add(new Run(text[position..]));
    }
}
