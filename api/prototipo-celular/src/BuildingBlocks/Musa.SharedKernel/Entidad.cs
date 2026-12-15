namespace Musa.SharedKernel;

/// Señal INTRACELULAR: un hecho del dominio que no sale de la célula (idea de jasontaylor y SmartPOS).
public interface IEventoDominio;

public abstract class Entidad
{
    private readonly List<IEventoDominio> _eventos = [];

    public IReadOnlyList<IEventoDominio> EventosDominio => _eventos;

    protected void Registrar(IEventoDominio evento) => _eventos.Add(evento);

    public void LimpiarEventos() => _eventos.Clear();
}
