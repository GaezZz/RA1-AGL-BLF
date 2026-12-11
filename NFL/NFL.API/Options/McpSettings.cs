namespace NFL.API.Options
{
    public class McpSettings
    {
        public string Enrutador { get; set; } = "Hibrido";

        //voy a meter tambien en el options lo del enrutadorLLM de la ia

        public string Endpoint { get; set; } = "http://127.0.0.1:5080/mcp";

        public string Modelo { get; set; } = "qwen/qwen3-4b-2507";
    }
}