using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;
using NFL.API.Data;
using NFL.API.Models;

namespace NFL.API.Repositories
{
    public class EfContratoRepository : IContratoRepository
    {
        private readonly NflDbContext _context;

        public EfContratoRepository(NflDbContext context)
        {
            _context = context;
        }

        public async Task<List<Contrato>> ObtenerTodosAsync()
        {
            return await _context.Contratos
                .AsNoTracking()
                .OrderBy(c => c.IdContrato)
                .ToListAsync();
        }

        public async Task<Contrato?> ObtenerPorIdAsync(int id)
        {
            return await _context.Contratos
                .AsNoTracking()
                .Where(c => c.IdContrato == id)
                .FirstOrDefaultAsync();
        }

        public async Task<Contrato> CrearAsync(Contrato nuevoContrato)
        {
            nuevoContrato.IdContrato = 0; // Deja que MySQL genere el id incremental
            await _context.Contratos.AddAsync(nuevoContrato);
            await _context.SaveChangesAsync();
            return nuevoContrato;
        }

        public async Task<Contrato?> ActualizarAsync(int id, Contrato contratoActualizado)
        {
            var existente = await _context.Contratos
                .Where(c => c.IdContrato == id)
                .FirstOrDefaultAsync();

            if (existente == null)
                return null;

            existente.Player = contratoActualizado.Player;
            existente.Team = contratoActualizado.Team;
            existente.Position = contratoActualizado.Position;
            existente.IsActive = contratoActualizado.IsActive;
            existente.YearSigned = contratoActualizado.YearSigned;
            existente.Years = contratoActualizado.Years;
            existente.Value = contratoActualizado.Value;
            existente.Guaranteed = contratoActualizado.Guaranteed;
            existente.DateOfBirth = contratoActualizado.DateOfBirth;
            existente.Height = contratoActualizado.Height;
            existente.Weight = contratoActualizado.Weight;
            existente.DraftOverall = contratoActualizado.DraftOverall;

            await _context.SaveChangesAsync();
            return existente;
        }

        public async Task<bool> EliminarAsync(int id)
        {
            var existente = await _context.Contratos
                .Where(c => c.IdContrato == id)
                .FirstOrDefaultAsync();

            if (existente == null)
                return false;

            _context.Contratos.Remove(existente);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<int> CargarDesdeCsvAsync(Stream archivoCsv)
        {
            var contratosParseados = new List<Contrato>();

            using var parser = new TextFieldParser(archivoCsv);
            parser.TextFieldType = FieldType.Delimited;
            parser.SetDelimiters(",");
            parser.HasFieldsEnclosedInQuotes = true;

            if (!parser.EndOfData)
            {
                parser.ReadFields();
            }

            while (!parser.EndOfData)
            {
                var cols = parser.ReadFields();
                if (cols == null || cols.Length < 13) continue;

                contratosParseados.Add(new Contrato
                {
                    Player = cols[1],
                    Team = cols[2],
                    Position = cols[3],
                    IsActive = ParseBool(cols[4]),
                    YearSigned = ParseInt(cols[5]),
                    Years = ParseInt(cols[6]),
                    Value = ParseDecimal(cols[7]),
                    Guaranteed = ParseDecimal(cols[8]),
                    DateOfBirth = ParseDate(cols[9]),
                    Height = ParseHeightToMeters(cols[10]),
                    Weight = ParseInt(cols[11]),
                    DraftOverall = ParseInt(cols[12])
                });
            }

            await _context.Contratos.ExecuteDeleteAsync();
            await _context.Contratos.AddRangeAsync(contratosParseados);
            await _context.SaveChangesAsync();

            return contratosParseados.Count;
        }

        private static int ParseInt(string? val) =>
            int.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out var res) ? res : 0;

        private static decimal ParseDecimal(string? val) =>
            decimal.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out var res) ? res : 0m;

        private static bool ParseBool(string? val) =>
            bool.TryParse(val, out var res) && res;

        private static DateTime ParseDate(string? val) =>
            DateTime.TryParse(val, CultureInfo.InvariantCulture, DateTimeStyles.None, out var res) ? res : DateTime.MinValue;

        private static decimal ParseHeightToMeters(string? val)
        {
            if (string.IsNullOrWhiteSpace(val)) return 0m;

            var limpio = val.Replace("\"", "").Trim();
            if (limpio.Contains('\''))
            {
                var partes = limpio.Split('\'');
                int pies = ParseInt(partes[0]);
                int pulgadas = partes.Length > 1 ? ParseInt(partes[1]) : 0;
                return Math.Round((pies * 0.3048m) + (pulgadas * 0.0254m), 2);
            }

            return ParseDecimal(limpio);
        }
    }
}