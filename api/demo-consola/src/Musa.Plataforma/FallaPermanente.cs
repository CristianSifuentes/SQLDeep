using Musa.Contratos;
namespace Musa.Plataforma;

/// <summary>
/// Escena 34 · R19. Un receptor la lanza cuando SABE que reintentar no va a cambiar nada: el cliente no existe, el dato
/// es inválido, la regla no se cumple. No es un error de red ni un servicio caído (eso sí se reintenta).
/// Quien decide qué hacer con ella es la política de reintentos (PoliticaDeReintentos.EsPermanente), no el receptor.
/// </summary>
public sealed class FallaPermanente(string mensaje, Exception? causa = null) : Exception(mensaje, causa);
