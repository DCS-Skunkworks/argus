namespace Argus.ViewModels;

public static class ExportLua
{
    public const string DcsBiosLines = """
        -- @DCS-BIOS start@
        dofile(lfs.writedir() .. [[Scripts/DCS-BIOS/BIOS.lua]])
        -- @DCS-BIOS end@
        """;
}
