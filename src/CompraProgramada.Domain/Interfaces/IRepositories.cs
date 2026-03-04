using CompraProgramada.Domain.Entities;

namespace CompraProgramada.Domain.Interfaces;

public interface IClienteRepository
{
    Task<Cliente?> GetByIdAsync(int id);
    Task<Cliente?> GetByIdWithCustodiaAsync(int id);
    Task<Cliente?> GetByCpfAsync(string cpf);
    Task<List<Cliente>> GetAtivosAsync();
    Task<Cliente> AddAsync(Cliente cliente);
    Task UpdateAsync(Cliente cliente);
}

public interface IContaGraficaRepository
{
    Task<ContaGrafica?> GetByClienteIdAsync(int clienteId);
    Task<ContaGrafica?> GetMasterAsync();
    Task<ContaGrafica> AddAsync(ContaGrafica conta);
    Task<int> GetProximoSequencialAsync();
}

public interface ICestaRepository
{
    Task<CestaRecomendacao?> GetAtivaAsync();
    Task<CestaRecomendacao?> GetByIdAsync(int id);
    Task<List<CestaRecomendacao>> GetHistoricoAsync();
    Task<CestaRecomendacao> AddAsync(CestaRecomendacao cesta);
    Task UpdateAsync(CestaRecomendacao cesta);
}

public interface ICustodiaRepository
{
    Task<List<CustodiaItem>> GetByContaGraficaIdAsync(int contaGraficaId);
    Task<CustodiaItem?> GetByContaETickerAsync(int contaGraficaId, string ticker);
    Task<CustodiaItem> AddAsync(CustodiaItem item);
    Task UpdateAsync(CustodiaItem item);
    Task RemoveAsync(CustodiaItem item);
}

public interface IOrdemCompraRepository
{
    Task<OrdemCompra?> GetByDataExecucaoAsync(DateTime data);
    Task<OrdemCompra> AddAsync(OrdemCompra ordem);
    Task UpdateAsync(OrdemCompra ordem);
}

public interface IDistribuicaoRepository
{
    Task<Distribuicao> AddAsync(Distribuicao distribuicao);
    Task<List<Distribuicao>> GetByClienteIdAsync(int clienteId);
}

public interface IHistoricoAporteRepository
{
    Task<HistoricoAporte> AddAsync(HistoricoAporte historico);
    Task<List<HistoricoAporte>> GetByClienteIdAsync(int clienteId);
}
