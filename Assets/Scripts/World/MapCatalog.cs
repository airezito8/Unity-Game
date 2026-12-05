using UnityEngine;

/// <summary>Definição de um mapa: paleta, luz, nevoeiro e conjunto de props.</summary>
public class MapDef
{
    public string name;
    public string tagline;
    public string description;
    public int propSet;

    public Color tint = Color.white;
    public Color sunColor = new Color(1f, 0.82f, 0.62f);
    public float sunIntensity = 1.15f;
    public float sunYaw = -38f;
    public float sunPitch = 16f;

    public Color fogColor = new Color(0.34f, 0.35f, 0.41f);
    public float fogDensity = 0.0092f;

    public Color skyTint = new Color(0.4f, 0.45f, 0.62f);
    public float atmosphere = 1.15f;
}

/// <summary>Catálogo dos mapas jogáveis (todos gerados por código).</summary>
public static class MapCatalog
{
    public static readonly MapDef[] All =
    {
        new MapDef
        {
            name = "PRAÇA CENTRAL",
            tagline = "SETOR 7 · ZONA URBANA",
            description = "Praça elevada com escadas, prédios à volta e rua aberta. Mapa equilibrado, com cobertura em anel.",
            propSet = 0,
            tint = Color.white,
            sunColor = new Color(1f, 0.82f, 0.62f),
            sunIntensity = 1.15f,
            sunYaw = -38f,
            sunPitch = 16f,
            fogColor = new Color(0.34f, 0.35f, 0.41f),
            fogDensity = 0.0092f,
            skyTint = new Color(0.4f, 0.45f, 0.62f),
            atmosphere = 1.15f
        },
        new MapDef
        {
            name = "ESTALEIRO · DOCA 9",
            tagline = "PORTO FLUVIAL · NÉVOA FRIA",
            description = "Docas de madeira, cabos de amarração e gruas. Luz fria e nevoeiro curto: os hostis aparecem de perto.",
            propSet = 1,
            tint = new Color(0.84f, 0.9f, 1f),
            sunColor = new Color(0.7f, 0.8f, 1f),
            sunIntensity = 0.92f,
            sunYaw = 28f,
            sunPitch = 11f,
            fogColor = new Color(0.2f, 0.27f, 0.35f),
            fogDensity = 0.0138f,
            skyTint = new Color(0.24f, 0.33f, 0.48f),
            atmosphere = 1.4f
        },
        new MapDef
        {
            name = "PÁTIO INDUSTRIAL",
            tagline = "FÁBRICA 4 · TURNO DA NOITE",
            description = "Tubagens, depósitos e tapetes rolantes. Muita cobertura alta e barris a arder a iluminar os corredores.",
            propSet = 2,
            tint = new Color(1f, 0.9f, 0.78f),
            sunColor = new Color(1f, 0.66f, 0.42f),
            sunIntensity = 1.2f,
            sunYaw = -72f,
            sunPitch = 21f,
            fogColor = new Color(0.42f, 0.32f, 0.26f),
            fogDensity = 0.0142f,
            skyTint = new Color(0.56f, 0.4f, 0.35f),
            atmosphere = 1.6f
        }
    };

    public static int Count { get { return All.Length; } }

    public static MapDef Get(int index)
    {
        if (index < 0) index = 0;
        if (index >= All.Length) index = All.Length - 1;
        return All[index];
    }

    public static MapDef Current { get { return Get(GameSettings.MapIndex); } }

    public static int Next(int index, int dir)
    {
        int n = All.Length;
        return ((index + dir) % n + n) % n;
    }
}
