namespace CompraProgramada.Application.DTOs;

// ===== Cliente DTOs =====

public record AdesaoRequest(string Nome, string Cpf, string Email, decimal ValorMensal);

public record AdesaoResponse(
    int ClienteId, string Nome, string Cpf, string Email,
    decimal ValorMensal, bool Ativo, DateTime DataAdesao,
    ContaGraficaDto ContaGrafica);

public record SaidaResponse(
    int ClienteId, string Nome, bool Ativo,
    DateTime? DataSaida, string Mensagem);

public record AlterarValorRequest(decimal NovoValorMensal);

public record AlterarValorResponse(
    int ClienteId, decimal ValorMensalAnterior,
    decimal ValorMensalNovo, DateTime DataAlteracao, string Mensagem);

public record ContaGraficaDto(int Id, string NumeroConta, string Tipo, DateTime DataCriacao);

// ===== Carteira / Rentabilidade DTOs =====

public record CarteiraResponse(
    int ClienteId, string Nome, string ContaGrafica, DateTime DataConsulta,
    ResumoCarteiraDto Resumo, List<AtivoCarteiraDto> Ativos);

public record ResumoCarteiraDto(
    decimal ValorTotalInvestido, decimal ValorAtualCarteira,
    decimal PlTotal, decimal RentabilidadePercentual);

public record AtivoCarteiraDto(
    string Ticker, int Quantidade, decimal PrecoMedio,
    decimal CotacaoAtual, decimal ValorAtual,
    decimal Pl, decimal PlPercentual, decimal ComposicaoCarteira);

public record RentabilidadeResponse(
    int ClienteId, string Nome, DateTime DataConsulta,
    ResumoCarteiraDto Rentabilidade,
    List<HistoricoAporteDto> HistoricoAportes,
    List<EvolucaoCarteiraDto> EvolucaoCarteira);

public record HistoricoAporteDto(DateTime Data, decimal Valor, string Parcela);

public record EvolucaoCarteiraDto(
    DateTime Data, decimal ValorCarteira,
    decimal ValorInvestido, decimal Rentabilidade);

// ===== Cesta DTOs =====

public record CestaRequest(string Nome, List<ItemCestaDto> Itens);

public record ItemCestaDto(string Ticker, decimal Percentual);

public record CestaResponse(
    int CestaId, string Nome, bool Ativa, DateTime DataCriacao,
    List<ItemCestaDto> Itens, bool RebalanceamentoDisparado,
    CestaDesativadaDto? CestaAnteriorDesativada,
    List<string>? AtivosRemovidos, List<string>? AtivosAdicionados,
    string Mensagem);

public record CestaAtualResponse(
    int CestaId, string Nome, bool Ativa, DateTime DataCriacao,
    List<ItemCestaComCotacaoDto> Itens);

public record ItemCestaComCotacaoDto(string Ticker, decimal Percentual, decimal? CotacaoAtual);

public record CestaDesativadaDto(int CestaId, string Nome, DateTime? DataDesativacao);

public record HistoricoCestasResponse(List<CestaHistoricoDto> Cestas);

public record CestaHistoricoDto(
    int CestaId, string Nome, bool Ativa,
    DateTime DataCriacao, DateTime? DataDesativacao,
    List<ItemCestaDto> Itens);

// ===== Motor de Compra DTOs =====

public record ExecutarCompraRequest(string DataReferencia);

public record ExecutarCompraResponse(
    DateTime DataExecucao, int TotalClientes, decimal TotalConsolidado,
    List<OrdemCompraDto> OrdensCompra,
    List<DistribuicaoDto> Distribuicoes,
    List<ResiduoDto> ResiduosCustMaster,
    int EventosIRPublicados, string Mensagem);

public record OrdemCompraDto(
    string Ticker, int QuantidadeTotal,
    List<DetalheOrdemDto> Detalhes,
    decimal PrecoUnitario, decimal ValorTotal);

public record DetalheOrdemDto(string Tipo, string Ticker, int Quantidade);

public record DistribuicaoDto(
    int ClienteId, string Nome, decimal ValorAporte,
    List<AtivoDistribuicaoDto> Ativos);

public record AtivoDistribuicaoDto(string Ticker, int Quantidade);

public record ResiduoDto(string Ticker, int Quantidade);

// ===== Custódia Master DTOs =====

public record CustodiaMasterResponse(
    ContaMasterDto ContaMaster,
    List<CustodiaMasterItemDto> Custodia,
    decimal ValorTotalResiduo);

public record ContaMasterDto(int Id, string NumeroConta, string Tipo);

public record CustodiaMasterItemDto(
    string Ticker, int Quantidade, decimal PrecoMedio,
    decimal? ValorAtual, string? Origem);

// ===== Erro DTOs =====

public record ErroResponse(string Erro, string Codigo);
