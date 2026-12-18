namespace Musa.SharedKernel;

/// Señal INTRACELULAR: un hecho del dominio que no sale de la célula (idea de jasontaylor y SmartPOS).
public interface IEventoDominio;

public abstract class Entidad
{
    private readonly List<IEventoDominio> _eventos = [];

    public IReadOnlyList<IEventoDominio> EventosDominio => _eventos;

    // ═══ PASO 8 de 14 (detalle) · [SharedKernel] guarda el evento de dominio en la entidad
    protected void Registrar(IEventoDominio evento) => _eventos.Add(evento);

    public void LimpiarEventos() => _eventos.Clear();
}
