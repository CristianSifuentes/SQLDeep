using Musa.Demo.Datos;
using Musa.Demo.Dominio;

namespace Musa.Demo.Tests;

/// <summary>
/// Funciones de aptitud de la escena 19. Sin caracterización nueva: la escena no toca nada existente
/// (la autoría es una relación nueva, no una columna en Productos), y las 79 pruebas anteriores siguen sin cambios.
/// </summary>
public class CreadorTests
{
    private static readonly CatalogoEnMemoria Catalogo = new(TimeSpan.Zero);
    private static readonly CreadoresEnMemoria Lector = new(Catalogo);

    private static async Task<IReadOnlyDictionary<int, Creador>> CreadoresAsync() =>
        (await Lector.CreadoresAsync()).ToDictionary(c => c.CreadorId);

    [Fact]
    public async Task Berger_es_el_autor_de_Modos_de_Ver()
    {
        var de = Autorias.De(31, await Lector.AutoriasAsync(), await CreadoresAsync());

        Assert.Equal([("John Berger", RolCreador.Autor)], de.Select(d => (d.Creador.Nombre, d.Rol)));
    }

    [Fact] // Lo que no se sabe no se inventa: las obras de arte quedan sin creador
    public async Task Sin_autoria_registrada_la_respuesta_es_vacia()
    {
        var autorias = await Lector.AutoriasAsync();
        var creadores = await CreadoresAsync();

        foreach (var id in new[] { 1, 2, 3, 22, 33 })
            Assert.Empty(Autorias.De(id, autorias, creadores));
    }

    [Fact] // G2: el rol vive en la relación, así una persona tiene varios roles en el mismo producto
    public void Una_persona_puede_ser_autora_y_artista_del_mismo_producto()
    {
        var creadores = new Dictionary<int, Creador> { [2] = new(2, "Frida Kahlo") };
        Autoria[] autorias = [new(30, 2, RolCreador.Autor), new(30, 2, RolCreador.Artista)];

        var de = Autorias.De(30, autorias, creadores);

        Assert.Equal([RolCreador.Artista, RolCreador.Autor], de.Select(d => d.Rol));
        Assert.All(de, d => Assert.Equal("Frida Kahlo", d.Creador.Nombre));
    }

    [Fact] // La FK en código: ninguna autoría apunta a un producto o un creador que no existe
    public async Task Ninguna_autoria_esta_huerfana()
    {
        var productos = (await Catalogo.ProductosAsync()).Select(p => p.ProductoId).ToHashSet();
        var creadores = await CreadoresAsync();

        Assert.All(await Lector.AutoriasAsync(), a =>
        {
            Assert.Contains(a.ProductoId, productos);
            Assert.True(creadores.ContainsKey(a.CreadorId));
        });
    }

    [Fact] // G8 abierta: Botero es el tema de su monografía, no su autor, y no se carga como creador
    public async Task Botero_no_figura_como_autor_de_su_monografia() =>
        Assert.DoesNotContain(await Lector.CreadoresAsync(), c => c.Nombre.Contains("Botero"));

    [Fact] // Sin duplicados: el mismo creador en el mismo rol del mismo producto aparece una sola vez
    public async Task Cada_autoria_es_unica()
    {
        var autorias = await Lector.AutoriasAsync();

        Assert.Equal(autorias.Count, autorias.Distinct().Count());
    }
}
