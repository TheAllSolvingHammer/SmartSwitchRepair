using System.Text.Json;
using SmartSwitchRepair.Core.Inspection;

namespace SmartSwitchRepair.Core.Structure;

/// <summary>Reads the file lists from one stretch of index text.</summary>
internal ref struct SegmentParser
{
    private const int RootFieldDepth = 1;
    private const int CategoryDepth = 2;
    private const int CategoryFieldDepth = 3;
    private const int EntryDepth = 4;
    private const int EntryFieldDepth = 5;

    private readonly int _textStart;
    private readonly bool _resumesInsideEntry;
    private readonly List<FileListPart> _lists = [];
    private readonly HashSet<string> _entryCategories = [];
    private Utf8JsonReader _reader;
    private bool _insideCategories;
    private string? _rootField;
    private string? _categoryField;
    private string? _category;
    private int? _declaredCount;
    private List<EntryPart>? _entries;
    private List<EntryField>? _fields;
    private int _entryStart;
    private string? _fieldName;
    private int _fieldStart;

    private SegmentParser(ReadOnlySpan<byte> text, int textStart, bool isLast, bool resumesInsideEntry)
    {
        _reader = new Utf8JsonReader(text, isLast, default);
        _textStart = textStart;
        _resumesInsideEntry = resumesInsideEntry;
    }

    private readonly bool IsFirstResumedList => _resumesInsideEntry && _lists.Count == 0;

    public static List<FileListPart>? Parse(
        ReadOnlySpan<byte> text, int textStart, bool isLast, bool resumesInsideEntry)
    {
        var parser = new SegmentParser(text, textStart, isLast, resumesInsideEntry);

        try
        {
            return parser.ReadAll() ? parser._lists : null;
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private bool ReadAll()
    {
        while (_reader.Read())
        {
            if (_entries is null)
            {
                ReadOutsideList();
            }
            else if (!ReadInsideList())
            {
                return false;
            }
        }

        if (_fields is not null)
        {
            EndEntry(hasEnd: false);
        }

        if (_entries is not null)
        {
            EndList(hasEnd: false);
        }

        return true;
    }

    private void ReadOutsideList()
    {
        var depth = _reader.CurrentDepth;

        switch (_reader.TokenType)
        {
            case JsonTokenType.PropertyName when depth == RootFieldDepth:
                _rootField = _reader.GetString();
                break;
            case JsonTokenType.StartArray when depth == RootFieldDepth:
                _insideCategories = _rootField == "IsApp";
                break;
            case JsonTokenType.EndArray when depth == RootFieldDepth:
                _insideCategories = false;
                break;
            case JsonTokenType.StartObject when depth == CategoryDepth:
                _category = null;
                _declaredCount = null;
                break;
            case JsonTokenType.PropertyName when depth == CategoryFieldDepth:
                _categoryField = _reader.GetString();
                break;
            case JsonTokenType.String when depth == CategoryFieldDepth && _categoryField == "Type":
                _category = _reader.GetString();
                break;
            case JsonTokenType.Number when depth == CategoryFieldDepth && _categoryField == "FileListCount":
                _declaredCount = _reader.TryGetInt32(out var count) ? count : null;
                break;
            case JsonTokenType.StartArray when IsFileList(depth):
                _entries = [];
                break;
        }
    }

    private readonly bool IsFileList(int depth) =>
        _insideCategories && depth == CategoryFieldDepth && _categoryField == "ListFileInfo";

    private bool ReadInsideList()
    {
        var depth = _reader.CurrentDepth;

        switch (_reader.TokenType)
        {
            case JsonTokenType.EndArray when depth == CategoryFieldDepth:
                EndList(hasEnd: true);
                return true;
            case JsonTokenType.StartObject when depth == EntryDepth:
                _fields = [];
                _entryStart = TokenStart;
                return true;
            case JsonTokenType.EndObject when depth == EntryDepth:
                EndEntry(hasEnd: true);
                return true;
            case JsonTokenType.PropertyName when depth == EntryFieldDepth:
                _fieldName = _reader.GetString();
                _fieldStart = TokenStart;
                return true;
        }

        if (_fields is null || _reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
        {
            return !IsFirstResumedList;
        }

        if (depth == EntryFieldDepth)
        {
            AddField();
        }

        return true;
    }

    private readonly int TokenStart => _textStart + (int)_reader.TokenStartIndex;

    private readonly int Position => _textStart + (int)_reader.BytesConsumed;

    private readonly void AddField()
    {
        var isText = _reader.TokenType == JsonTokenType.String;
        var quote = isText ? 1 : 0;

        _fields!.Add(new EntryField(
            _fieldName!,
            new ByteRange(_fieldStart, Position),
            new ByteRange(TokenStart + quote, Position - quote),
            isText && !_reader.ValueIsEscaped));

        if (isText && _fieldName == "CategoryType")
        {
            _entryCategories.Add(_reader.GetString()!);
        }
    }

    private void EndEntry(bool hasEnd)
    {
        var hasStart = !(IsFirstResumedList && _entries!.Count == 0);
        var start = hasStart || _fields!.Count == 0 ? _entryStart : _fields[0].Whole.Start;
        var end = hasEnd ? Position : _fields!.Count > 0 ? _fields[^1].Whole.End : start;

        _entries!.Add(new EntryPart(new ByteRange(start, end), hasStart, hasEnd, _fields!));
        _fields = null;
    }

    private void EndList(bool hasEnd)
    {
        var category = _category ?? (_entryCategories.Count == 1 ? _entryCategories.Single() : null);

        _lists.Add(new FileListPart(category, _declaredCount, !IsFirstResumedList, hasEnd, _entries!));
        _entries = null;
        _entryCategories.Clear();
    }
}
