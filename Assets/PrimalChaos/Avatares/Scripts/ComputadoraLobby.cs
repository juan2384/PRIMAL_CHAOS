using System.Text;
using UnityEngine;

// Lógica de la computadora del lobby. Los tres botones (OPTION 1, 2, 3) y el teclado físico
// llaman a AlPulsar(id). La pantalla se dibuja con tres textos (titulo, cuerpo, pie).
public class ComputadoraLobby : MonoBehaviour
{
    public TextMesh titulo, cuerpo, pie;

    enum Pantalla { Inicio, Codigo, Modos, Mapas, Tipos, Buscando, Nombre }

    const int LargoCodigo = 4, LargoNombre = 12;

    Pantalla pantalla = Pantalla.Inicio;
    string entrada = "", mensaje = "", codigoCreado = "";
    DefinicionModo modo;
    OpcionTexto mapa, tipo;
    ResultadoSala? resultadoBusqueda;
    bool resultadoMostrado;
    float inicioBusqueda, siguienteRefresco;
    long esperaNombre;

    void Start() => Dibujar();

    // ---------- entrada ----------
    public void AlPulsar(string id)
    {
        Sonar(Sonidos.Click, 0.6f);
        switch (id)
        {
            case "OPT1": Ir(Pantalla.Codigo); return;
            case "OPT2": Ir(Pantalla.Modos); return;
            case "OPT3": Ir(Pantalla.Nombre); return;
            case "ESC": Atras(); return;
            case "BORRAR":
                if (EscribeTexto && entrada.Length > 0) { entrada = entrada.Substring(0, entrada.Length - 1); mensaje = ""; Dibujar(); }
                return;
            case "ENTRAR": Entrar(); return;
            case "CREAR": if (pantalla == Pantalla.Codigo) Crear(); return;
        }
        if (id.Length == 1) Tecla(id[0]);
    }

    bool EscribeTexto => pantalla == Pantalla.Codigo || pantalla == Pantalla.Nombre;

    void Tecla(char c)
    {
        switch (pantalla)
        {
            case Pantalla.Codigo:
                if (entrada.Length < LargoCodigo) { entrada += c; mensaje = ""; Dibujar(); }
                break;
            case Pantalla.Nombre:
                if (entrada.Length < LargoNombre) { entrada += c; mensaje = ""; Dibujar(); }
                break;
            case Pantalla.Modos:
                if (c >= '1' && c - '1' < CatalogoModos.Todos.Length) ElegirModo(c - '1');
                break;
            case Pantalla.Mapas:
                if (c >= '1' && c - '1' < modo.mapas.Length) { mapa = modo.mapas[c - '1']; SiguienteDespuesDeMapa(); }
                break;
            case Pantalla.Tipos:
                if (c >= '1' && c - '1' < modo.tipos.Length) { tipo = modo.tipos[c - '1']; Buscar(); }
                break;
        }
    }

    void Ir(Pantalla p)
    {
        if (pantalla == Pantalla.Buscando) Servicios.Salas.CancelarBusqueda();
        pantalla = p;
        entrada = ""; mensaje = "";
        modo = null; mapa = null; tipo = null;
        if (p == Pantalla.Nombre) Servicios.Nombre.ConsultarEspera(s => { esperaNombre = s; Dibujar(); });
        Dibujar();
    }

    void Atras()
    {
        switch (pantalla)
        {
            case Pantalla.Buscando: Servicios.Salas.CancelarBusqueda(); pantalla = Pantalla.Modos; modo = null; mapa = null; tipo = null; break;
            case Pantalla.Tipos: pantalla = modo.elegirMapa ? Pantalla.Mapas : Pantalla.Modos; break;
            case Pantalla.Mapas: pantalla = Pantalla.Modos; break;
            default: pantalla = Pantalla.Inicio; break;
        }
        entrada = ""; mensaje = "";
        Dibujar();
    }

    // ---------- modos ----------
    void ElegirModo(int i)
    {
        modo = CatalogoModos.Todos[i]; mapa = null; tipo = null;
        if (modo.elegirMapa && modo.mapas.Length > 0) pantalla = Pantalla.Mapas;
        else { mapa = modo.mapas.Length > 0 ? modo.mapas[0] : null; SiguienteDespuesDeMapa(); return; }
        Dibujar();
    }

    void SiguienteDespuesDeMapa()
    {
        if (modo.elegirTipo && modo.tipos.Length > 0) { pantalla = Pantalla.Tipos; Dibujar(); }
        else Buscar();
    }

    void Buscar()
    {
        pantalla = Pantalla.Buscando;
        resultadoBusqueda = null; resultadoMostrado = false; mensaje = "";
        inicioBusqueda = Time.time;
        Servicios.Salas.BuscarPublica(modo.id, mapa != null ? mapa.id : null, tipo != null ? tipo.id : null,
            r => resultadoBusqueda = r);
        Dibujar();
    }

    void Update()
    {
        if (pantalla != Pantalla.Buscando || resultadoMostrado) return;
        if (resultadoBusqueda.HasValue && Time.time >= inicioBusqueda + 1.2f)
        {
            resultadoMostrado = true;
            mensaje = resultadoBusqueda.Value.mensaje;
            Sonar(resultadoBusqueda.Value.estado == EstadoSala.Ok ? Sonidos.Exito : Sonidos.Fallo, 0.8f);
            Dibujar();
        }
        else if (Time.time >= siguienteRefresco) { siguienteRefresco = Time.time + 0.5f; Dibujar(); }
    }

    // ---------- código y nombre ----------
    void Entrar()
    {
        if (pantalla == Pantalla.Codigo)
        {
            Servicios.Salas.Unirse(entrada, r =>
            {
                mensaje = r.mensaje;
                Sonar(r.estado == EstadoSala.Ok ? Sonidos.Exito : Sonidos.Fallo, 0.8f);
            });
            Dibujar();
        }
        else if (pantalla == Pantalla.Nombre)
        {
            Servicios.Nombre.Cambiar(entrada, r =>
            {
                mensaje = r.mensaje;
                if (r.segundosRestantes > 0) esperaNombre = r.segundosRestantes;
                if (r.estado == EstadoNombre.Ok) entrada = "";
                Sonar(r.estado == EstadoNombre.Ok ? Sonidos.Exito : Sonidos.Fallo, 0.8f);
            });
            Dibujar();
        }
    }

    void Crear()
    {
        Servicios.Salas.CrearPrivada(r =>
        {
            mensaje = r.mensaje;
            if (r.estado == EstadoSala.Ok) codigoCreado = r.codigo;
            Sonar(r.estado == EstadoSala.Ok ? Sonidos.Exito : Sonidos.Fallo, 0.8f);
        });
        Dibujar();
    }

    // ---------- pantalla ----------
    void Dibujar()
    {
        if (!titulo || !cuerpo || !pie) return;
        var sb = new StringBuilder();
        string tit = "PRIMAL CHAOS", p = "";
        switch (pantalla)
        {
            case Pantalla.Inicio:
                sb.Append("Bienvenido al lobby.\n\n");
                sb.Append("OPTION 1 — CODE     sala privada\n");
                sb.Append("OPTION 2 — MODES    partida pública\n");
                sb.Append("OPTION 3 — NAME     cambiar tu nombre");
                p = "Pulsa uno de los tres botones junto al teclado";
                break;
            case Pantalla.Codigo:
                tit = "OPTION 1 — CODE";
                sb.Append("CÓDIGO:  ").Append(FormatearCodigo()).Append("\n\n");
                if (codigoCreado != "") sb.Append("Tu sala privada: ").Append(codigoCreado).Append("\nCompártelo con tus amigos\n\n");
                sb.Append(mensaje);
                p = "ENTRAR unirse    CREAR sala privada nueva    ESC volver\nServicio: " + Servicios.Salas.Nombre;
                break;
            case Pantalla.Modos:
                tit = "OPTION 2 — MODES";
                for (int i = 0; i < CatalogoModos.Todos.Length; i++)
                    sb.Append(i + 1).Append(" — ").Append(CatalogoModos.Todos[i].nombre).Append('\n').Append("     ").Append(CatalogoModos.Todos[i].descripcion).Append('\n');
                p = "Pulsa el número del modo en el teclado    ESC volver";
                break;
            case Pantalla.Mapas:
                tit = modo.nombre;
                sb.Append("ELIGE EL MAPA\n\n");
                for (int i = 0; i < modo.mapas.Length; i++) sb.Append(i + 1).Append(" — ").Append(modo.mapas[i].nombre).Append('\n');
                p = "Pulsa el número del mapa    ESC volver";
                break;
            case Pantalla.Tipos:
                tit = modo.nombre;
                sb.Append("ELIGE EL TIPO DE PARTIDA\n\n");
                for (int i = 0; i < modo.tipos.Length; i++)
                    sb.Append(i + 1).Append(" — ").Append(modo.tipos[i].nombre).Append('\n').Append("     ").Append(modo.tipos[i].descripcion).Append('\n');
                p = "Pulsa el número del tipo    ESC volver";
                break;
            case Pantalla.Buscando:
                tit = "PARTIDA PÚBLICA";
                sb.Append(modo.nombre);
                if (mapa != null) sb.Append("  ·  ").Append(mapa.nombre);
                if (tipo != null) sb.Append("  ·  ").Append(tipo.nombre);
                sb.Append("\nDuración: 2:30\n\n");
                if (resultadoMostrado) sb.Append(mensaje);
                else sb.Append("Buscando partida").Append(new string('.', 1 + (int)(Time.time * 2f) % 3));
                p = "ESC cancelar\nServicio: " + Servicios.Salas.Nombre;
                break;
            case Pantalla.Nombre:
                tit = "OPTION 3 — NAME";
                sb.Append("NOMBRE ACTUAL:  ").Append(PerfilLocal.Nombre).Append('\n');
                sb.Append("NUEVO NOMBRE:   ").Append(entrada).Append("_\n\n");
                sb.Append("De 3 a 12 letras o números. Un cambio cada 7 días.\n");
                if (esperaNombre > 0) sb.Append("Podrás cambiarlo en: ").Append(Duracion(esperaNombre)).Append('\n');
                if (mensaje != "") sb.Append('\n').Append(mensaje);
                p = "ENTRAR guardar    BORRAR    ESC volver\nServicio: " + Servicios.Nombre.Nombre;
                break;
        }
        titulo.text = tit; cuerpo.text = sb.ToString(); pie.text = p;
    }

    string FormatearCodigo()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < LargoCodigo; i++) sb.Append(i < entrada.Length ? entrada[i] : '_').Append(' ');
        return sb.ToString().TrimEnd();
    }

    static string Duracion(long s)
    {
        long d = s / 86400, h = s % 86400 / 3600, m = s % 3600 / 60;
        return d + " d " + h + " h " + m + " min";
    }

    void Sonar(AudioClip clip, float volumen) =>
        Sonidos.Reproducir(clip, transform.position + Vector3.up * 1.5f, volumen);
}
