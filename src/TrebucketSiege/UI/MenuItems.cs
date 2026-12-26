using System;
using System.Collections.Generic;
using System.Text;

namespace TrebucketSiege.UI;

/// <summary>
/// A row in a <see cref="Menu"/>. Texts are functions, re-read every frame, which makes
/// language changes and value updates show up instantly without any refresh code.
/// </summary>
public abstract class MenuItem
{
    /// <summary>Creates an item with a label.</summary>
    /// <param name="label">Returns the text on the left of the row.</param>
    protected MenuItem(Func<string> label)
    {
        Label = label;
    }

    /// <summary>Text on the left of the row (or centered, when there is no value).</summary>
    public Func<string> Label { get; }

    /// <summary>Text shown on the right side of the row, or null for plain buttons.</summary>
    public virtual string? Value => null;

    /// <summary>True if left/right (or clicking the row halves) changes the value.</summary>
    public virtual bool IsAdjustable => false;

    /// <summary>False to show the row dimmed and ignore activation.</summary>
    public virtual bool IsEnabled => true;

    /// <summary>True if the row wants the typed characters (text fields).</summary>
    public virtual bool CapturesText => false;

    /// <summary>Called on Enter, click or the A button.</summary>
    public virtual void Activate()
    {
    }

    /// <summary>Called on left/right.</summary>
    /// <param name="direction">-1 for left, 1 for right.</param>
    public virtual void Adjust(int direction)
    {
    }

    /// <summary>Called with each typed character, when <see cref="CapturesText"/> is true.</summary>
    /// <param name="character">The typed character.</param>
    public virtual void Type(char character)
    {
    }

    /// <summary>Called on Backspace, when <see cref="CapturesText"/> is true.</summary>
    public virtual void Erase()
    {
    }
}

/// <summary>A row that runs an action. It can also show an informative value on the right.</summary>
public sealed class ButtonItem : MenuItem
{
    private readonly Action _onActivate;
    private readonly Func<string?>? _value;
    private readonly Func<bool>? _enabled;

    /// <summary>Creates a button.</summary>
    /// <param name="label">Text of the button.</param>
    /// <param name="onActivate">What happens when it is activated.</param>
    /// <param name="value">Optional status text on the right (e.g. "Locked").</param>
    /// <param name="enabled">Optional rule that enables or disables the button.</param>
    public ButtonItem(Func<string> label, Action onActivate, Func<string?>? value = null, Func<bool>? enabled = null)
        : base(label)
    {
        _onActivate = onActivate;
        _value = value;
        _enabled = enabled;
    }

    /// <inheritdoc />
    public override string? Value => _value?.Invoke();

    /// <inheritdoc />
    public override bool IsEnabled => _enabled?.Invoke() ?? true;

    /// <inheritdoc />
    public override void Activate() => _onActivate();
}

/// <summary>A number changed in steps, shown as a percentage (volumes).</summary>
public sealed class SliderItem : MenuItem
{
    private readonly Func<int> _get;
    private readonly Action<int> _set;
    private readonly int _step;
    private readonly int _min;
    private readonly int _max;
    private readonly Func<int, string> _format;

    /// <summary>Creates a slider.</summary>
    /// <param name="label">Text of the row.</param>
    /// <param name="get">Reads the current value.</param>
    /// <param name="set">Stores a new value.</param>
    /// <param name="step">Change per left/right.</param>
    /// <param name="min">Lowest value.</param>
    /// <param name="max">Highest value.</param>
    /// <param name="format">How the value is shown; defaults to a percentage.</param>
    public SliderItem(
        Func<string> label,
        Func<int> get,
        Action<int> set,
        int step = 10,
        int min = 0,
        int max = 100,
        Func<int, string>? format = null)
        : base(label)
    {
        _get = get;
        _set = set;
        _step = step;
        _min = min;
        _max = max;
        _format = format ?? (value => $"{value}%");
    }

    /// <inheritdoc />
    public override string Value => _format(_get());

    /// <inheritdoc />
    public override bool IsAdjustable => true;

    /// <inheritdoc />
    public override void Adjust(int direction) =>
        _set(Math.Clamp(_get() + direction * _step, _min, _max));
}

/// <summary>Cycles through a fixed list of options (language, theme, difficulty...).</summary>
/// <typeparam name="T">Type of the options.</typeparam>
public sealed class ChoiceItem<T> : MenuItem
{
    private readonly IReadOnlyList<T> _options;
    private readonly Func<T> _get;
    private readonly Action<T> _set;
    private readonly Func<T, string> _format;

    /// <summary>Creates a choice row.</summary>
    /// <param name="label">Text of the row.</param>
    /// <param name="options">All options, in display order.</param>
    /// <param name="get">Reads the current option.</param>
    /// <param name="set">Stores a new option.</param>
    /// <param name="format">Turns an option into display text.</param>
    public ChoiceItem(Func<string> label, IReadOnlyList<T> options, Func<T> get, Action<T> set, Func<T, string> format)
        : base(label)
    {
        _options = options;
        _get = get;
        _set = set;
        _format = format;
    }

    /// <inheritdoc />
    public override string Value => _format(_get());

    /// <inheritdoc />
    public override bool IsAdjustable => true;

    /// <inheritdoc />
    public override void Activate() => Adjust(1);

    /// <inheritdoc />
    public override void Adjust(int direction)
    {
        if (_options.Count == 0)
        {
            return;
        }

        var current = _get();
        var index = 0;
        for (var i = 0; i < _options.Count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(_options[i], current))
            {
                index = i;
                break;
            }
        }

        // The double modulo keeps the index positive when going left from the first option.
        var next = ((index + direction) % _options.Count + _options.Count) % _options.Count;
        _set(_options[next]);
    }
}

/// <summary>A text field (the player's name). Shows a blinking cursor while selected.</summary>
public sealed class TextInputItem : MenuItem
{
    private readonly StringBuilder _text;
    private readonly int _maxLength;
    private readonly Func<char, bool> _isAllowed;

    /// <summary>Creates a text field.</summary>
    /// <param name="label">Text of the row.</param>
    /// <param name="initialText">Starting content.</param>
    /// <param name="maxLength">Maximum number of characters.</param>
    /// <param name="isAllowed">Rejects characters the font cannot draw.</param>
    public TextInputItem(Func<string> label, string initialText, int maxLength, Func<char, bool> isAllowed)
        : base(label)
    {
        _text = new StringBuilder(initialText);
        _maxLength = maxLength;
        _isAllowed = isAllowed;
    }

    /// <summary>Current content.</summary>
    public string Text => _text.ToString();

    /// <summary>Replaces the content, e.g. with the answer of an on-screen keyboard.</summary>
    /// <param name="text">New content; rejected characters and the excess length are dropped.</param>
    public void Replace(string text)
    {
        _text.Clear();
        foreach (var character in text)
        {
            Type(character);
        }
    }

    /// <summary>Whether the cursor is visible; toggled by the owning scene to make it blink.</summary>
    public bool ShowCursor { get; set; }

    /// <inheritdoc />
    public override string Value => ShowCursor ? Text + "_" : Text + " ";

    /// <inheritdoc />
    public override bool CapturesText => true;

    /// <inheritdoc />
    public override void Type(char character)
    {
        if (_text.Length < _maxLength && _isAllowed(character))
        {
            _text.Append(character);
        }
    }

    /// <inheritdoc />
    public override void Erase()
    {
        if (_text.Length > 0)
        {
            _text.Length--;
        }
    }
}
