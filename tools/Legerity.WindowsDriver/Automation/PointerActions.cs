namespace Legerity.WindowsDriver.Automation;

using System.Drawing;
using System.Text.Json;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using Legerity.WindowsDriver.Exceptions;
using Legerity.WindowsDriver.Models;

internal sealed class PointerActions
{
    private const string ElementKey = "element-6066-11e4-a52e-4f735466cecf";
    private readonly HashSet<MouseButton> pressedButtons = [];

    public async Task PerformAsync(DriverSession session, PointerActionsRequest request, CancellationToken cancellationToken)
    {
        if (request.Actions is not { } sources)
        {
            throw InvalidAction("An actions array is required.");
        }

        if (sources.Length == 0)
        {
            return;
        }

        if (sources is not [ { Type: "pointer", Parameters: { PointerType: null or "mouse" } or null, Actions: { } actions } ])
        {
            throw InvalidAction("Only one mouse pointer source is supported.");
        }

        foreach (var action in actions)
        {
            ValidateAction(action);
        }

        try
        {
            foreach (var action in actions)
            {
                cancellationToken.ThrowIfCancellationRequested();
                switch (action!.Type)
                {
                    case "pointerMove":
                        if (pressedButtons.Count == 0 && session.RootElement is Window window)
                        {
                            window.Focus();
                        }

                        var target = GetPosition(session, action);
                        Mouse.Position = target;
                        if (Mouse.Position != target)
                        {
                            throw new WebDriverException(WebDriverErrors.ElementNotInteractable,
                                $"Could not move the cursor to screen position ({target.X}, {target.Y}). An unlocked interactive desktop is required.", 400);
                        }

                        break;
                    case "pointerDown":
                        ChangeButtonState(GetButton(action.Button), true);
                        break;
                    case "pointerUp":
                        ChangeButtonState(GetButton(action.Button), false);
                        break;
                }

                if (action.Duration is > 0)
                {
                    await Task.Delay(action.Duration.Value, cancellationToken);
                }
            }
        }
        catch
        {
            Release();
            throw;
        }
    }

    public void Release()
    {
        lock (pressedButtons)
        {
            foreach (var button in pressedButtons)
            {
                Mouse.Up(button);
            }

            pressedButtons.Clear();
        }
    }

    private void ChangeButtonState(MouseButton button, bool press)
    {
        lock (pressedButtons)
        {
            if (press && pressedButtons.Add(button))
            {
                Mouse.Down(button);
            }
            else if (!press && pressedButtons.Remove(button))
            {
                Mouse.Up(button);
            }
        }
    }

    private static void ValidateAction(PointerAction? action)
    {
        if (action is null || action.Duration is < 0)
        {
            throw InvalidAction("A pointer action and nonnegative duration are required.");
        }

        switch (action.Type)
        {
            case "pause":
                break;
            case "pointerDown" or "pointerUp":
                GetButton(action.Button);
                break;
            case "pointerMove" when action.X.HasValue && action.Y.HasValue &&
                (action.Origin.ValueKind == JsonValueKind.Undefined ||
                 action.Origin.ValueKind == JsonValueKind.String && action.Origin.GetString() is "viewport" or "pointer" ||
                 action.Origin.ValueKind == JsonValueKind.Object && action.Origin.TryGetProperty(ElementKey, out var element) &&
                 element.ValueKind == JsonValueKind.String):
                break;
            default:
                throw InvalidAction($"Unsupported or invalid pointer action: {action.Type}.");
        }
    }

    private static Point GetPosition(DriverSession session, PointerAction action)
    {
        if (action.Origin.ValueKind == JsonValueKind.Object)
        {
            var id = action.Origin.GetProperty(ElementKey).GetString()!;
            var element = session.GetElement(id);
            if (!element.TryGetClickablePoint(out var center))
            {
                var bounds = element.BoundingRectangle;
                center = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
            }

            return new Point(center.X + action.X!.Value, center.Y + action.Y!.Value);
        }

        if (action.Origin.ValueKind == JsonValueKind.String && action.Origin.GetString() == "pointer")
        {
            var position = Mouse.Position;
            return new Point(position.X + action.X!.Value, position.Y + action.Y!.Value);
        }

        var viewport = session.GetWindowRect();
        return new Point(viewport.X + action.X!.Value, viewport.Y + action.Y!.Value);
    }

    private static MouseButton GetButton(int? button) => button switch
    {
        0 => MouseButton.Left,
        1 => MouseButton.Middle,
        2 => MouseButton.Right,
        3 => MouseButton.XButton1,
        4 => MouseButton.XButton2,
        _ => throw InvalidAction("Mouse button must be between 0 and 4."),
    };

    private static WebDriverException InvalidAction(string message) => new(WebDriverErrors.InvalidArgument, message, 400);
}
