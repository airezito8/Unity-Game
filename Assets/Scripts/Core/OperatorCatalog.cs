using UnityEngine;

/// <summary>Aparência de um operador jogável (avatar).</summary>
public class OperatorDef
{
    public string name;
    public string role;
    public string note;

    public Color uniform = new Color(0.3f, 0.28f, 0.22f);
    public Color gear = new Color(0.11f, 0.11f, 0.1f);
    public Color glove = new Color(0.1f, 0.09f, 0.08f);
    public Color gloveLight = new Color(0.24f, 0.22f, 0.19f);
    public Color visor = new Color(1f, 0.28f, 0.08f);
    public Color accent = new Color(1f, 0.58f, 0.16f);
}

/// <summary>Catálogo de avatares/operadores escolhidos no menu principal.</summary>
public static class OperatorCatalog
{
    public static readonly OperatorDef[] All =
    {
        new OperatorDef
        {
            name = "VULTURE",
            role = "ASSALTO",
            note = "Uniforme de deserto, luvas de couro. Equilibrado em todas as ondas.",
            uniform = new Color(0.3f, 0.28f, 0.22f),
            gear = new Color(0.11f, 0.11f, 0.1f),
            glove = new Color(0.1f, 0.09f, 0.08f),
            gloveLight = new Color(0.26f, 0.24f, 0.2f),
            visor = new Color(1f, 0.55f, 0.1f),
            accent = new Color(1f, 0.58f, 0.16f)
        },
        new OperatorDef
        {
            name = "RANGER",
            role = "RECONHECIMENTO",
            note = "Verde floresta com óculos âmbar. Perfil baixo, pensado para flanquear.",
            uniform = new Color(0.2f, 0.26f, 0.19f),
            gear = new Color(0.1f, 0.12f, 0.09f),
            glove = new Color(0.12f, 0.13f, 0.1f),
            gloveLight = new Color(0.22f, 0.25f, 0.19f),
            visor = new Color(1f, 0.72f, 0.18f),
            accent = new Color(0.55f, 0.85f, 0.35f)
        },
        new OperatorDef
        {
            name = "SABLE",
            role = "TÁTICO NOTURNO",
            note = "Azul-escuro e visor azul. Camuflagem para o Estaleiro e a noite da fábrica.",
            uniform = new Color(0.17f, 0.2f, 0.26f),
            gear = new Color(0.08f, 0.09f, 0.11f),
            glove = new Color(0.09f, 0.1f, 0.12f),
            gloveLight = new Color(0.19f, 0.22f, 0.27f),
            visor = new Color(0.45f, 0.78f, 1f),
            accent = new Color(0.4f, 0.72f, 1f)
        },
        new OperatorDef
        {
            name = "NOMAD",
            role = "DEMOLIÇÃO",
            note = "Areia e ferrugem, luvas reforçadas. Destaque máximo nos barris a arder.",
            uniform = new Color(0.35f, 0.27f, 0.2f),
            gear = new Color(0.15f, 0.11f, 0.08f),
            glove = new Color(0.14f, 0.11f, 0.08f),
            gloveLight = new Color(0.3f, 0.24f, 0.16f),
            visor = new Color(1f, 0.42f, 0.12f),
            accent = new Color(1f, 0.45f, 0.2f)
        },
        new OperatorDef
        {
            name = "ECHO",
            role = "GUERRA ELETRÓNICA",
            note = "Armadura branca com visor ciano. Sensores de nova geração para o Citadel 9.",
            uniform = new Color(0.72f, 0.76f, 0.8f),
            gear = new Color(0.13f, 0.16f, 0.2f),
            glove = new Color(0.1f, 0.12f, 0.15f),
            gloveLight = new Color(0.55f, 0.72f, 0.8f),
            visor = new Color(0.35f, 0.95f, 1f),
            accent = new Color(0.3f, 0.9f, 1f)
        },
        new OperatorDef
        {
            name = "NOVA",
            role = "VANGUARDA ORBITAL",
            note = "Fato selado grafite e magenta. Preparado para o calor do Núcleo 07.",
            uniform = new Color(0.16f, 0.15f, 0.2f),
            gear = new Color(0.07f, 0.06f, 0.09f),
            glove = new Color(0.08f, 0.07f, 0.1f),
            gloveLight = new Color(0.32f, 0.22f, 0.38f),
            visor = new Color(1f, 0.35f, 0.85f),
            accent = new Color(1f, 0.32f, 0.7f)
        }
    };

    public static int Count { get { return All.Length; } }

    public static OperatorDef Get(int index)
    {
        if (index < 0) index = 0;
        if (index >= All.Length) index = All.Length - 1;
        return All[index];
    }

    public static OperatorDef Current { get { return Get(GameSettings.OperatorIndex); } }

    public static int Next(int index, int dir)
    {
        int n = All.Length;
        return ((index + dir) % n + n) % n;
    }
}
