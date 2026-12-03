using System.IO;
using LogHub.Importing;

namespace LogHub.Tests.Fakes;

/// <summary>Вместо файла отдаёт строку: запоминает запрошенный путь и то, закрыт ли читатель.</summary>
public sealed class FakeTextFileOpener : ITextFileOpener
{
    private readonly string _text;

    public FakeTextFileOpener(string text)
    {
        _text = text;
    }

    public string OpenedPath { get; private set; }

    public TrackingReader Reader { get; private set; }

    public TextReader Open(string path)
    {
        OpenedPath = path;
        Reader = new TrackingReader(_text);
        return Reader;
    }

    public sealed class TrackingReader : StringReader
    {
        public TrackingReader(string text)
            : base(text)
        {
        }

        public bool Disposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }
    }
}
