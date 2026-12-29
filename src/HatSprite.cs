using Godot;

namespace SlayTheNoob;

/// A single input-transparent sprite. Positions are in canvas coordinates.
/// Texture is embedded so there is no editor, PCK or external file path requirement.
internal sealed class HatSprite
{
    private ImageTexture? _texture;
    private Sprite2D? _sprite;

    private static ImageTexture LoadHat()
    {
        using var stream = typeof(HatSprite).Assembly.GetManifestResourceStream("SlayTheNoob.noob.png")
            ?? throw new InvalidDataException("NOOB sprite missing");
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        using var image = new Image();
        if (image.LoadPngFromBuffer(bytes.ToArray()) != Error.Ok)
            throw new InvalidDataException("Invalid hat PNG");
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    public void Clear()
    {
        if (GodotObject.IsInstanceValid(_sprite) && !_sprite!.IsQueuedForDeletion())
        {
            _sprite.Hide();
            _sprite.QueueFree();
        }
        _sprite = null;
    }

    public void Place(Node parent, Rect2 box, Transform2D? head, Fit? fit, float facing = 0)
    {
        if (box.Size.Y <= 0 || !box.IsFinite()) { Clear(); return; }
        if (!GodotObject.IsInstanceValid(_sprite) || _sprite!.IsQueuedForDeletion() ||
            _sprite.GetParent() != parent)
        {
            Clear();
            _texture ??= LoadHat();
            _sprite = new Sprite2D
            {
                Name = "SlayTheNoobHat", Texture = _texture, TopLevel = false, ZIndex = 0,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
                Centered = false
            };
            parent.AddChild(_sprite);
        }

        // Image margins included. Anchor the paper hem a few pixels into the silhouette.
        float h = box.Size.Y;
        var anchor = new Vector2(box.GetCenter().X, box.Position.Y + h * 0.045f);
        if (head?.Origin is Vector2 p && p.IsFinite() && box.Grow(h * 0.35f).HasPoint(p))
            anchor = p - Vector2.Down * (h * 0.115f);
        float side = Mathf.Clamp(h * 0.44f, 50f, 136f);
        float angle = 0;
        if (head.HasValue && fit?.Resolve(head.Value, box) is { } pose)
        {
            anchor = pose.center;
            angle = pose.tilt;
            side = pose.side;
        }
        // Keep normal scene order and inherited tint. The head pose is already in
        // canvas space, so set the complete global transform once to avoid applying
        // a co-op parent's scale, rotation or reflection twice.
        // The rest pose leans toward the fire. Project around the hem so
        // the attachment point and readable lettering survive parent mirroring.
        angle += facing * .14f;
        if (head is null) anchor.X += facing * box.Size.X * .075f;
        float squeeze = 1 - .13f * Mathf.Abs(facing);
        var origin = anchor - new Vector2(side * .5f * squeeze, side * .965f).Rotated(angle);
        float scale = side / _texture!.GetWidth();
        var axis = Vector2.FromAngle(angle) * scale;
        _sprite.GlobalTransform = new Transform2D(axis * squeeze, new Vector2(-axis.Y, axis.X), origin);
    }
}
