using NFL.API.Models;

namespace NFL.API.Repositories
{
    public interface IContratoRepository
    {
        Task<List<Contrato>> ObtenerTodosAsync();
        Task<Contrato?> ObtenerPorIdAsync(int id);
        Task<Contrato> CrearAsync(Contrato nuevoContrato);
        Task<Contrato?> ActualizarAsync(int id, Contrato contratoActualizado);
        Task<bool> EliminarAsync(int id);
        Task<int> CargarDesdeCsvAsync(Stream archivoCsv); //cargar el dataset del tiron, para usarlo en memoria y luego se elimine
    }
}