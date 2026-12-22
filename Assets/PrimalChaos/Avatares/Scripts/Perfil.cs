using System;
using UnityEngine;

// ---------- Perfil del jugador local ----------
public static class PerfilLocal
{
    const string ClaveNombre = "PrimalChaos.Nombre";
    static string nombre;
    public static event Action<string> NombreCambiado;
    public static int Nivel = 1;     // lo calculará el servidor de progresión

    public static string Nombre => nombre ?? (nombre = PlayerPrefs.GetString(ClaveNombre, "GORILA"));

    public static void Fijar(string nuevo)
    {
        nombre = nuevo;
        PlayerPrefs.SetString(ClaveNombre, nuevo);
        PlayerPrefs.Save();
        NombreCambiado?.Invoke(nuevo);
    }
}

// ---------- Filtro de nombres ----------
public static class FiltroNombres
{
    // Lista inicial y corta. El filtro de verdad debe vivir en el servidor, con una lista completa.
    static readonly string[] Prohibidas =
    {
        "PUTA", "PUTO", "MIERDA", "PENDEJO", "PENDEJA", "IDIOTA", "ESTUPIDO", "CABRON", "VERGA",
        "FUCK", "SHIT", "BITCH", "CUNT", "ASSHOLE", "NAZI", "ADMIN", "DEVELOPER", "DESARROLLADOR"
    };

    public static bool Permitido(string n)
    {
        string t = "";
        foreach (char c in n.ToUpperInvariant())
        {
            switch (c)
            {
                case '0': t += 'O'; break;
                case '1': t += 'I'; break;
                case '3': t += 'E'; break;
                case '4': t += 'A'; break;
                case '5': t += 'S'; break;
                case '7': t += 'T'; break;
                case '_': break;
                default: t += c; break;
            }
        }
        foreach (var p in Prohibidas) if (t.Contains(p)) return false;
        return true;
    }
}

// ---------- Servicio de nombres ----------
public enum EstadoNombre { Ok, Vacio, Corto, Largo, Prohibido, Duplicado, Espera, SinServicio, Error }

public struct ResultadoNombre
{
    public EstadoNombre estado;
    public long segundosRestantes;
    public string mensaje;
}

public interface IServicioNombre
{
    string Nombre { get; }
    void ConsultarEspera(Action<long> segundosRestantes);
    void Cambiar(string nuevo, Action<ResultadoNombre> alTerminar);
}

// SOLO PARA PROBAR LA INTERFAZ. El límite de 7 días y los nombres duplicados NO se pueden garantizar
// en el visor: se puede saltar cambiando la hora o reinstalando. Eso exige el servidor (cuentas).
public class NombrePruebaLocal : IServicioNombre
{
    const string ClaveUltimo = "PrimalChaos.NombreUltimoCambio";
    const long Espera = 7L * 24 * 3600;

    public string Nombre => "PRUEBA LOCAL (no seguro)";

    static long Ahora() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    long Falta()
    {
        long.TryParse(PlayerPrefs.GetString(ClaveUltimo, "0"), out long ultimo);
        long falta = ultimo + Espera - Ahora();
        return falta > 0 ? falta : 0;
    }

    public void ConsultarEspera(Action<long> segundosRestantes) => segundosRestantes(Falta());

    public void Cambiar(string nuevo, Action<ResultadoNombre> alTerminar)
    {
        nuevo = (nuevo ?? "").Trim().ToUpperInvariant();
        if (nuevo.Length == 0) { alTerminar(Fallo(EstadoNombre.Vacio, "ERROR: el nombre no puede estar vacío")); return; }
        if (nuevo.Length < 3) { alTerminar(Fallo(EstadoNombre.Corto, "ERROR: mínimo 3 caracteres")); return; }
        if (nuevo.Length > 12) { alTerminar(Fallo(EstadoNombre.Largo, "ERROR: máximo 12 caracteres")); return; }
        foreach (char c in nuevo)
            if (!((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')))
            { alTerminar(Fallo(EstadoNombre.Prohibido, "ERROR: solo letras y números")); return; }
        if (!FiltroNombres.Permitido(nuevo)) { alTerminar(Fallo(EstadoNombre.Prohibido, "ERROR: nombre no permitido")); return; }
        if (nuevo == PerfilLocal.Nombre) { alTerminar(Fallo(EstadoNombre.Duplicado, "ERROR: ese ya es tu nombre")); return; }
        long falta = Falta();
        if (falta > 0)
        { alTerminar(new ResultadoNombre { estado = EstadoNombre.Espera, segundosRestantes = falta, mensaje = "ERROR: aún no puedes cambiarlo" }); return; }
        PerfilLocal.Fijar(nuevo);
        PlayerPrefs.SetString(ClaveUltimo, Ahora().ToString());
        PlayerPrefs.Save();
        alTerminar(new ResultadoNombre { estado = EstadoNombre.Ok, segundosRestantes = Espera, mensaje = "NOMBRE CAMBIADO A " + nuevo });
    }

    static ResultadoNombre Fallo(EstadoNombre e, string m) => new ResultadoNombre { estado = e, mensaje = m };
}
