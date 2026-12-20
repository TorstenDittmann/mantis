using System.Runtime.InteropServices;
using static Mantis.Platform.MacOS.ObjC;

namespace Mantis.Platform.MacOS;

// The content view as an NSTextInputClient. AppKit's input context calls these methods while it composes text from
// dead keys or an input method: setMarkedText for the composition in progress and insertText for committed text.
internal sealed unsafe partial class CocoaWindow
{
    private const string RangeType = "{_NSRange=QQ}";
    private const string RectType = "{CGRect={CGPoint=dd}{CGSize=dd}}";
    private string _marked = "";

    private static nint RegisterViewClass()
    {
        nint cls = objc_allocateClassPair(Class("NSView"), "MantisView", 0);
        if (cls == 0) return Class("MantisView");
        void Add(string selector, nint implementation, string types) => class_addMethod(cls, Sel(selector), implementation, types);
        Add("acceptsFirstResponder", (nint)(delegate* unmanaged<nint, nint, byte>)&Yes, "c@:");
        Add("resetCursorRects", (nint)(delegate* unmanaged<nint, nint, void>)&ResetCursorRects, "v@:");
        Add("hasMarkedText", (nint)(delegate* unmanaged<nint, nint, byte>)&HasMarkedText, "c@:");
        Add("markedRange", (nint)(delegate* unmanaged<nint, nint, NSRange>)&MarkedRange, RangeType + "@:");
        Add("selectedRange", (nint)(delegate* unmanaged<nint, nint, NSRange>)&SelectedRange, RangeType + "@:");
        Add("setMarkedText:selectedRange:replacementRange:",
            (nint)(delegate* unmanaged<nint, nint, nint, NSRange, NSRange, void>)&SetMarkedText, $"v@:@{RangeType}{RangeType}");
        Add("unmarkText", (nint)(delegate* unmanaged<nint, nint, void>)&UnmarkText, "v@:");
        Add("validAttributesForMarkedText", (nint)(delegate* unmanaged<nint, nint, nint>)&ValidAttributes, "@@:");
        Add("attributedSubstringForProposedRange:actualRange:",
            (nint)(delegate* unmanaged<nint, nint, NSRange, NSRange*, nint>)&AttributedSubstring, $"@@:{RangeType}^{RangeType}");
        Add("insertText:replacementRange:", (nint)(delegate* unmanaged<nint, nint, nint, NSRange, void>)&InsertText, $"v@:@{RangeType}");
        Add("characterIndexForPoint:", (nint)(delegate* unmanaged<nint, nint, CGPoint, nuint>)&CharacterIndex, "Q@:{CGPoint=dd}");
        Add("firstRectForCharacterRange:actualRange:",
            (nint)(delegate* unmanaged<nint, nint, NSRange, NSRange*, CGRect>)&FirstRect, $"{RectType}@:{RangeType}^{RangeType}");
        Add("doCommandBySelector:", (nint)(delegate* unmanaged<nint, nint, nint, void>)&DoCommand, "v@::");
        nint protocol = objc_getProtocol("NSTextInputClient");
        if (protocol != 0) class_addProtocol(cls, protocol);
        objc_registerClassPair(cls);
        return cls;
    }

    private static string? Text(nint value)
    {
        if (value == 0) return null;
        // An NSAttributedString or an NSString.
        if (SendBool(value, Sel("isKindOfClass:"), Class("NSAttributedString")) != 0) value = Send(value, Sel("string"));
        return ToManaged(value);
    }

    private void EndComposition()
    {
        if (_marked.Length == 0) return;
        _marked = "";
        EventQueue.Push(new Event { Kind = EventKind.TextEditing, Text = "" });
        nint context = Send(_view, Sel("inputContext"));
        if (context != 0) Send(context, Sel("discardMarkedText"));
    }

    [UnmanagedCallersOnly]
    private static byte HasMarkedText(nint self, nint selector) =>
        Views.TryGetValue(self, out var window) && window._marked.Length > 0 ? (byte)1 : (byte)0;

    [UnmanagedCallersOnly]
    private static NSRange MarkedRange(nint self, nint selector) =>
        Views.TryGetValue(self, out var window) && window._marked.Length > 0
            ? new NSRange { Location = 0, Length = (nuint)window._marked.Length } : NSRange.NotFound;

    [UnmanagedCallersOnly]
    private static NSRange SelectedRange(nint self, nint selector) =>
        Views.TryGetValue(self, out var window) ? new NSRange { Location = (nuint)window._marked.Length } : NSRange.NotFound;

    [UnmanagedCallersOnly]
    private static void SetMarkedText(nint self, nint selector, nint text, NSRange selected, NSRange replacement)
    {
        if (!Views.TryGetValue(self, out var window) || !window._text) return;
        string marked = Text(text) ?? "";
        if (marked == window._marked) return;
        window._marked = marked;
        int caret = (int)Math.Min(selected.Location, (nuint)marked.Length);
        EventQueue.Push(new Event { Kind = EventKind.TextEditing, Text = marked, X = caret });
    }

    [UnmanagedCallersOnly]
    private static void UnmarkText(nint self, nint selector)
    {
        if (!Views.TryGetValue(self, out var window) || window._marked.Length == 0) return;
        window._marked = "";
        EventQueue.Push(new Event { Kind = EventKind.TextEditing, Text = "" });
    }

    [UnmanagedCallersOnly]
    private static nint ValidAttributes(nint self, nint selector) => Send(Class("NSArray"), Sel("array"));

    [UnmanagedCallersOnly]
    private static nint AttributedSubstring(nint self, nint selector, NSRange range, NSRange* actual) => 0;

    [UnmanagedCallersOnly]
    private static void InsertText(nint self, nint selector, nint text, NSRange replacement)
    {
        if (!Views.TryGetValue(self, out var window) || !window._text) return;
        if (window._marked.Length > 0)
        {
            window._marked = "";
            EventQueue.Push(new Event { Kind = EventKind.TextEditing, Text = "" });
        }
        PushText(Text(text));
    }

    [UnmanagedCallersOnly]
    private static nuint CharacterIndex(nint self, nint selector, CGPoint point) => NSRange.NotFound.Location;

    // Where the input method places its candidate window: just below the bottom left of the content.
    [UnmanagedCallersOnly]
    private static CGRect FirstRect(nint self, nint selector, NSRange range, NSRange* actual)
    {
        if (actual != null) *actual = range;
        nint window = Send(self, Sel("window"));
        if (window == 0) return default;
        var inWindow = SendPoint(self, Sel("convertPoint:toView:"), new CGPoint(), 0);
        return SendRect(window, Sel("convertRectToScreen:"), new CGRect { Origin = inWindow, Size = new CGSize { Width = 1, Height = 20 } });
    }

    // Commands such as moveLeft: or insertNewline: arrive as key events already. Doing nothing also avoids the beep.
    [UnmanagedCallersOnly]
    private static void DoCommand(nint self, nint selector, nint command) { }
}
