using System;
using System.Collections.Generic;

public enum EstadoSala { Ok, NoExiste, CodigoInvalido, SinServicio, Error }

public struct ResultadoSala
{
    public EstadoSala estado;
    public string codigo;
    public string mensaje;
}

// Contrato con el servicio de salas. La versión real (Photon Fusion 2 + servidor) debe implementarlo.
public interface IServicioSalas
{
    string Nombre { get; }
    void CrearPrivada(Action<ResultadoSala> alTerminar);
    void Unirse(string codigo, Action<ResultadoSala> alTerminar);
    void BuscarPublica(string modoId, string mapaId, string tipoId, Action<ResultadoSala> alTerminar);
    void CancelarBusqueda();
}

// Servicios activos. Para pasar a producción, sustituye estos dos objetos por los reales.
public static class Servicios
{
    public static IServicioSalas Salas = new SalasPruebaLocal();
    public static IServicioNombre Nombre = new NombrePruebaLocal();
}

// SOLO PARA PROBAR LA INTERFAZ. No hay red ni otros jugadores: los códigos viven en la memoria
// de este visor y desaparecen al cerrar la aplicación.
public class SalasPruebaLocal : IServicioSalas
{
    const string Letras = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    static readonly HashSet<string> creados = new HashSet<string>();

    public string Nombre => "PRUEBA LOCAL (sin red)";

    public void CrearPrivada(Action<ResultadoSala> alTerminar)
    {
        string c;
        do
        {
            c = "";
            for (int i = 0; i < 4; i++) c += Letras[UnityEngine.Random.Range(0, Letras.Length)];
        } while (creados.Contains(c));
        creados.Add(c);
        alTerminar(new ResultadoSala { estado = EstadoSala.Ok, codigo = c, mensaje = "SALA PRIVADA CREADA (prueba local)" });
    }

    public void Unirse(string codigo, Action<ResultadoSala> alTerminar)
    {
        codigo = (codigo ?? "").Trim().ToUpperInvariant();
        if (codigo.Length != 4)
        { alTerminar(new ResultadoSala { estado = EstadoSala.CodigoInvalido, mensaje = "ERROR: el código tiene 4 caracteres" }); return; }
        foreach (char ch in codigo)
            if (!char.IsLetterOrDigit(ch) || ch > 'Z')
            { alTerminar(new ResultadoSala { estado = EstadoSala.CodigoInvalido, mensaje = "ERROR: solo letras y números" }); return; }
        if (!creados.Contains(codigo))
        { alTerminar(new ResultadoSala { estado = EstadoSala.NoExiste, mensaje = "ERROR: ese código no existe" }); return; }
        alTerminar(new ResultadoSala { estado = EstadoSala.Ok, codigo = codigo, mensaje = "CÓDIGO VÁLIDO " + codigo + " (prueba local: aún no entras a una sala real)" });
    }

    public void BuscarPublica(string modoId, string mapaId, string tipoId, Action<ResultadoSala> alTerminar) =>
        alTerminar(new ResultadoSala { estado = EstadoSala.SinServicio, mensaje = "Aún no hay servidor de partidas.\nSe conectará con el multijugador." });

    public void CancelarBusqueda() { }
}
