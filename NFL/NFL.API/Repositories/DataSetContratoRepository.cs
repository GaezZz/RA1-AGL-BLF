using System.Data;
using System.Globalization;
using Microsoft.VisualBasic.FileIO;
using NFL.API.Models;

namespace NFL.API.Repositories
{
    public class DataSetContratoRepository : IContratoRepository
    {
        private readonly DataSet _dataSet;
        private readonly DataTable _tablaContratos;
        private readonly object _lock = new();

        public DataSetContratoRepository(IConfiguration configuration)
        {
            _dataSet = new DataSet("NflDataSet");
            _tablaContratos = new DataTable("Contratos");

            _tablaContratos.Columns.Add("IdContrato", typeof(int));
            _tablaContratos.Columns.Add("Player", typeof(string));
            _tablaContratos.Columns.Add("Team", typeof(string));
            _tablaContratos.Columns.Add("Position", typeof(string));
            _tablaContratos.Columns.Add("IsActive", typeof(bool));
            _tablaContratos.Columns.Add("YearSigned", typeof(int));
            _tablaContratos.Columns.Add("Years", typeof(int));
            _tablaContratos.Columns.Add("Value", typeof(decimal));
            _tablaContratos.Columns.Add("Guaranteed", typeof(decimal));
            _tablaContratos.Columns.Add("DateOfBirth", typeof(DateTime));
            _tablaContratos.Columns.Add("Height", typeof(decimal));
            _tablaContratos.Columns.Add("Weight", typeof(int));
            _tablaContratos.Columns.Add("DraftOverall", typeof(int));

            _tablaContratos.PrimaryKey = new[] { _tablaContratos.Columns["IdContrato"]! };
            _dataSet.Tables.Add(_tablaContratos);

            // Carga automática al arrancar leyendo la ruta de appsettings.json
            var rutaRelativa = configuration["DatasetSettings:CsvInicial"];
            if (!string.IsNullOrWhiteSpace(rutaRelativa))
            {
                var rutaCompleta = Path.Combine(AppContext.BaseDirectory, rutaRelativa);
                if (File.Exists(rutaCompleta))
                {
                    using var stream = File.OpenRead(rutaCompleta);
                    CargarDesdeCsvAsync(stream).GetAwaiter().GetResult();
                }

            }
        }

        public Task<int> CargarDesdeCsvAsync(Stream archivoCsv)
        {
            lock (_lock)
            {
                _tablaContratos.Clear();

                using var parser = new TextFieldParser(archivoCsv);
                parser.TextFieldType = FieldType.Delimited;
                parser.SetDelimiters(",");
                parser.HasFieldsEnclosedInQuotes = true;

                // Saltar la cabecera
                if (!parser.EndOfData)
                {
                    parser.ReadFields();
                }

                while (!parser.EndOfData)
                {
                    var cols = parser.ReadFields();
                    if (cols == null || cols.Length < 13) continue;

                    var contrato = new Contrato
                    {
                        IdContrato = ParseInt(cols[0]),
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
                    };

                    InsertarFila(contrato);
                }

                _dataSet.AcceptChanges();
                return Task.FromResult(_tablaContratos.Rows.Count);
            }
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

        private void InsertarFila(Contrato c)
        {
            var row = _tablaContratos.NewRow();
            RellenarFila(row, c);
            _tablaContratos.Rows.Add(row);
        }

        private static void RellenarFila(DataRow row, Contrato c)
        {
            row["IdContrato"] = c.IdContrato;
            row["Player"] = c.Player;
            row["Team"] = c.Team;
            row["Position"] = c.Position;
            row["IsActive"] = c.IsActive;
            row["YearSigned"] = c.YearSigned;
            row["Years"] = c.Years;
            row["Value"] = c.Value;
            row["Guaranteed"] = c.Guaranteed;
            row["DateOfBirth"] = c.DateOfBirth;
            row["Height"] = c.Height;
            row["Weight"] = c.Weight;
            row["DraftOverall"] = c.DraftOverall;
        }

        private static Contrato MapearFila(DataRow row)
        {
            return new Contrato
            {
                IdContrato = Convert.ToInt32(row["IdContrato"]),
                Player = row["Player"]?.ToString() ?? string.Empty,
                Team = row["Team"]?.ToString() ?? string.Empty,
                Position = row["Position"]?.ToString() ?? string.Empty,
                IsActive = Convert.ToBoolean(row["IsActive"]),
                YearSigned = Convert.ToInt32(row["YearSigned"]),
                Years = Convert.ToInt32(row["Years"]),
                Value = Convert.ToDecimal(row["Value"]),
                Guaranteed = Convert.ToDecimal(row["Guaranteed"]),
                DateOfBirth = Convert.ToDateTime(row["DateOfBirth"]),
                Height = Convert.ToDecimal(row["Height"]),
                Weight = Convert.ToInt32(row["Weight"]),
                DraftOverall = Convert.ToInt32(row["DraftOverall"])
            };
        }

        public Task<List<Contrato>> ObtenerTodosAsync()
        {
            lock (_lock)
            {
                var lista = _tablaContratos.Rows
                    .Cast<DataRow>()
                    .Where(r => r.RowState != DataRowState.Deleted)
                    .Select(MapearFila)
                    .ToList();

                return Task.FromResult(lista);
            }
        }

        public Task<Contrato?> ObtenerPorIdAsync(int id)
        {
            lock (_lock)
            {
                var row = _tablaContratos.Rows.Find(id);
                if (row == null || row.RowState == DataRowState.Deleted)
                    return Task.FromResult<Contrato?>(null);

                return Task.FromResult<Contrato?>(MapearFila(row));
            }
        }

        public Task<Contrato> CrearAsync(Contrato nuevoContrato)
        {
            lock (_lock)
            {
                var filasActivas = _tablaContratos.Rows
                    .Cast<DataRow>()
                    .Where(r => r.RowState != DataRowState.Deleted)
                    .ToList();

                nuevoContrato.IdContrato = filasActivas.Count > 0
                    ? filasActivas.Max(r => Convert.ToInt32(r["IdContrato"])) + 1
                    : 1;

                InsertarFila(nuevoContrato);
                return Task.FromResult(nuevoContrato);
            }
        }

        public Task<Contrato?> ActualizarAsync(int id, Contrato contratoActualizado)
        {
            lock (_lock)
            {
                var row = _tablaContratos.Rows.Find(id);
                if (row == null || row.RowState == DataRowState.Deleted)
                    return Task.FromResult<Contrato?>(null);

                contratoActualizado.IdContrato = id;
                RellenarFila(row, contratoActualizado);
                return Task.FromResult<Contrato?>(MapearFila(row));
            }
        }

        public Task<bool> EliminarAsync(int id)
        {
            lock (_lock)
            {
                var row = _tablaContratos.Rows.Find(id);
                if (row == null || row.RowState == DataRowState.Deleted)
                    return Task.FromResult(false);

                row.Delete();
                return Task.FromResult(true);
            }
        }
    }
}