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
            description = "Praça elevada com memorial, esplanada, quiosque e paragem de autocarro. Ruas abertas e cobertura em anel.",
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
            description = "Cais de madeira sobre o rio, navio atracado, armazém aberto e pilhas de contentores. Nevoeiro frio e luz de cais.",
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
            description = "Linha férrea, catwalk elevado, ponte de tubagens, silos e tapete rolante. Corredores apertados e luz quente.",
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
        },
        new MapDef
        {
            name = "CITADEL 9 · ÓRBITA BAIXA",
            tagline = "ESTAÇÃO ORBITAL · SETOR NEON",
            description = "Praça de metal polido com anel holográfico, monólitos de energia e painéis neon. Céu profundo e reflexos frios.",
            propSet = 3,
            tint = new Color(0.82f, 0.9f, 1f),
            sunColor = new Color(0.64f, 0.8f, 1f),
            sunIntensity = 0.9f,
            sunYaw = 34f,
            sunPitch = 14f,
            fogColor = new Color(0.1f, 0.16f, 0.27f),
            fogDensity = 0.0102f,
            skyTint = new Color(0.16f, 0.24f, 0.45f),
            atmosphere = 1.5f
        },
        new MapDef
        {
            name = "NÚCLEO 07 · REATOR",
            tagline = "REATOR DE FUSÃO · ZONA QUENTE",
            description = "Núcleo cilíndrico incandescente, tubagens de arrefecimento e passadiços em anel. Luz verde-azul e calor laranja.",
            propSet = 4,
            tint = new Color(1f, 0.94f, 0.88f),
            sunColor = new Color(1f, 0.72f, 0.5f),
            sunIntensity = 1.0f,
            sunYaw = -56f,
            sunPitch = 18f,
            fogColor = new Color(0.18f, 0.24f, 0.24f),
            fogDensity = 0.0118f,
            skyTint = new Color(0.28f, 0.42f, 0.45f),
            atmosphere = 1.35f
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
