using Godot;

public partial class HollowView : Sprite2D
{
    // Rasterize the old Hollow silhouette once for all Y-sorted sprites.
    public static Texture2D CreateTexture()
    {
        using var image = new Image();
        image.LoadSvgFromString("""
            <svg xmlns="http://www.w3.org/2000/svg" width="26" height="34">
              <ellipse cx="13" cy="27" rx="12" ry="6" fill="#080610" opacity=".72"/>
              <path d="M3 27 L6 10 H20 L23 27 L16 24 L13 27 L9 24 Z" fill="#47616a"/>
              <circle cx="13" cy="8" r="7" fill="#c4c4ad"/>
              <g fill="#ff693d" stroke="#201525" stroke-width="1.5">
                <circle cx="10" cy="9" r="2"/><circle cx="16" cy="9" r="2"/>
              </g>
            </svg>
            """);
        return ImageTexture.CreateFromImage(image);
    }
}
