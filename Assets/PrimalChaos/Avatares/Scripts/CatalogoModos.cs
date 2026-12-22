using System;

// Catálogo de modos. Para añadir un modo nuevo basta con agregar una entrada en "Todos".
[Serializable]
public class OpcionTexto
{
    public string id, nombre, descripcion;
}

[Serializable]
public class DefinicionModo
{
    public string id, nombre, descripcion;
    public bool elegirMapa, elegirTipo;
    public OpcionTexto[] mapas = new OpcionTexto[0];
    public OpcionTexto[] tipos = new OpcionTexto[0];
}

public static class CatalogoModos
{
    public const float DuracionPartida = 150f;     // 2 min 30 s

    // El orden fija los números 1, 2 y 3 del teclado de la computadora.
    public static readonly DefinicionModo[] Todos =
    {
        new DefinicionModo
        {
            id = "monster", nombre = "BE THE MONSTER", elegirMapa = true, elegirTipo = true,
            descripcion = "Uno es el monstruo; los demás sobreviven.",
            mapas = new[] { new OpcionTexto { id = "backrooms", nombre = "BACKROOMS" } },
            tipos = new[]
            {
                new OpcionTexto { id = "infection", nombre = "INFECTION", descripcion = "Los eliminados se convierten en monstruos." },
                new OpcionTexto { id = "normal", nombre = "NORMAL", descripcion = "Un solo monstruo; los eliminados vuelven al lobby." }
            }
        },
        new DefinicionModo
        {
            id = "hideseek", nombre = "HIDE & SEEK",
            descripcion = "Uno busca y los demás se esconden.",
            mapas = new[] { new OpcionTexto { id = "forest", nombre = "FOREST" } }
        },
        new DefinicionModo
        {
            id = "roulette", nombre = "RUSSIAN ROULETTE",
            descripcion = "Ruleta ficticia de azar, sin armas."
        }
    };
}
