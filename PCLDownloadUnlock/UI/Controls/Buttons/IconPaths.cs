using Avalonia.Media;

namespace PCLDownloadUnlock.UI.Controls;

public static class IconPaths
{
    private static readonly Dictionary<string, string> Paths = new()
    {
        ["lucide/minus"] = "M5,12 H19",
        ["lucide/x"] = "M6,6 L18,18 M18,6 L6,18",
        ["lucide/arrow-left"] = "M19,12 H5 M11,18 L5,12 L11,6",
        ["lucide/arrow-right"] = "M5,12 H19 M13,6 L19,12 L13,18",
        ["lucide/arrow-up-right"] = "M7,17 L17,7 M8,7 H17 V16",
        ["lucide/check"] = "M5,12 L10,17 L19,7",
        ["lucide/download"] = "M12,3 V15 M7,10 L12,15 L17,10 M4,17 V20 H20 V17",
        ["lucide/shield-check"] = "M12,22 C8,19 4,16 4,12 V5 L12,2 L20,5 V12 C20,16 16,19 12,22 M8,11 L11,14 L16,9",
        ["lucide/circle-alert"] = "M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 M12,8 V12 M12,16 L12,16.1",
        ["lucide/circle-help"] = "M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 M9.1,9 A3,3 0 1 1 14.6,10.5 C12.8,11.5 12,12 12,14 M12,17 L12,17.1",
        ["lucide/info"] = "M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 M12,16 V11 M12,8 L12,8.1",
        ["lucide/monitor"] = "M3,5 A2,2 0 0 1 5,3 H19 A2,2 0 0 1 21,5 V15 A2,2 0 0 1 19,17 H5 A2,2 0 0 1 3,15 Z M8,21 H16 M12,17 V21",
        ["lucide/sun"] = "M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 M12,1 V3 M12,21 V23 M1,12 H3 M21,12 H23 M4.2,4.2 L5.6,5.6 M18.4,18.4 L19.8,19.8 M19.8,4.2 L18.4,5.6 M5.6,18.4 L4.2,19.8",
        ["lucide/moon"] = "M20.5,13.2 A8.5,8.5 0 0 1 10.8,3.5 A8.5,8.5 0 1 0 20.5,13.2 Z",
        ["lucide/globe"] = "M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 M3,12 H21 M12,3 C15.2,6.2 15.2,17.8 12,21 M12,3 C8.8,6.2 8.8,17.8 12,21",
        ["lucide/earth"] = "M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 M3.5,9 H20.5 M3.5,15 H20.5 M12,3 C15.4,6.2 15.4,17.8 12,21 M12,3 C8.6,6.2 8.6,17.8 12,21",
        ["lucide/refresh-cw"] = "M21,3 V9 H15 M21,9 A9,9 0 0 0 6,6 M3,21 V15 H9 M3,15 A9,9 0 0 0 18,18",
        ["lucide/undo-2"] = "M9,4 L4,9 L9,14 M4,9 H15 A5,5 0 0 1 15,19 H12",
        ["lucide/folder-open"] = "M3,9 V5 A1,1 0 0 1 4,4 H10 L12,6 H20 A1,1 0 0 1 21,7 V9 M3,9 H22 L19,19 H3 Z",
        ["lucide/trash-2"] = "M4,7 H20 M9,7 V4 H15 V7 M6,7 L7,20 H17 L18,7 M10,11 V16 M14,11 V16",
        ["lucide/palette"] = "M12,22 A10,10 0 1 1 22,12 C22,15 20,16 18,16 H15 C13,16 12,18 13,19.5 C14,21 13,22 12,22 M7.5,10.5 A1,1 0 1 0 7.5,10.6 M11,7 A1,1 0 1 0 11,7.1 M15.5,8 A1,1 0 1 0 15.5,8.1 M6,14.5 A1,1 0 1 0 6,14.6",
        ["lucide/target"] = "M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 M17,12 A5,5 0 1 1 7,12 A5,5 0 1 1 17,12 M12,12 L12,12.1",
        ["lucide/rotate-ccw"] = "M3,4 V10 H9 M3,10 A9,9 0 1 1 5.6,18.4"
    };

    public static Geometry Parse(string name) =>
        Geometry.Parse(Paths.GetValueOrDefault(name, Paths["lucide/circle-alert"]));
}
