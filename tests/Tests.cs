using System;
using System.Collections.Generic;
using CS1Skins;

/// <summary>Checks the logic that needs no game.</summary>
internal static class Tests
{
    private static int _failed, _passed;

    private static void Check(bool ok, string name)
    {
        if (ok) _passed++;
        else { _failed++; Console.WriteLine("FAILED: " + name); }
    }

    private static int Main()
    {
        Check(Text.Name == "Skins", "the name in the game is Skins");
        Check(Text.Description.IndexOf("CS1_Skins") >= 0, "the description names the file");
        Part light = Part.LightOf(null, 40f);
        Check(light.Kind == PartKind.Light && light.Name == null, "none is a light with no name");
        Part pillar = Part.PillarOf(0, null);
        Check(pillar.Kind == PartKind.Pillar && pillar.Name == null, "none is a pillar with no name");
        List<Part> a = new List<Part> { Part.LightOf("Lamp", 32f), Part.PillarOf(1, "Pier") };
        List<Part> b = Part.CopyList(a);
        Check(Part.SameList(a, b), "a copied list is the same");
        b[0].Distance = 20f;
        Check(!Part.SameList(a, b), "a changed distance is a different skin");
        Check(Text.Distance == "Distance", "the panel can name the distance");
        Check(Text.PipetteHelp.IndexOf("copy") >= 0, "the pipette says that it copies a look");
        Keep.Read(new string[] { "fav light:Lamp", "hide tree:Oak" });
        Check(Keep.IsFavourite("light", "Lamp"), "a favourite name is kept");
        Check(Keep.IsHidden("tree", "Oak"), "a hidden name is kept");
        string[] saved = Keep.Write();
        Keep.Read(saved);
        Check(Keep.IsFavourite("light", "Lamp") && Keep.IsHidden("tree", "Oak"), "the kept names can be written and read");
        Console.WriteLine(_passed + " passed, " + _failed + " failed.");
        return _failed == 0 ? 0 : 1;
    }
}
