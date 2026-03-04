using CompraProgramada.Domain.Entities;

namespace CompraProgramada.Domain.Interfaces;

public interface ICotahistParser
{
    IEnumerable<CotacaoB3> ParseArquivo(string caminhoArquivo);
    CotacaoB3? ObterCotacaoFechamento(string pastaCotacoes, string ticker);
    Dictionary<string, decimal> ObterCotacoesFechamento(string pastaCotacoes, IEnumerable<string> tickers);
}

public interface IKafkaProducer
{
    Task PublicarIRDedoDuroAsync(object mensagem);
    Task PublicarIRVendaAsync(object mensagem);
}
