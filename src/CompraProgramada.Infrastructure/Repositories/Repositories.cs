using CompraProgramada.Domain.Entities;
using CompraProgramada.Domain.Enums;
using CompraProgramada.Domain.Interfaces;
using CompraProgramada.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CompraProgramada.Infrastructure.Repositories;

public class ClienteRepository : IClienteRepository
{
    private readonly AppDbContext _context;
    public ClienteRepository(AppDbContext context) => _context = context;

    public async Task<Cliente?> GetByIdAsync(int id)
        => await _context.Clientes.FindAsync(id);

    public async Task<Cliente?> GetByIdWithCustodiaAsync(int id)
        => await _context.Clientes
            .Include(c => c.ContaGrafica)
                .ThenInclude(cg => cg!.Custodia)
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task<Cliente?> GetByCpfAsync(string cpf)
        => await _context.Clientes.FirstOrDefaultAsync(c => c.Cpf == cpf);

    public async Task<List<Cliente>> GetAtivosAsync()
        => await _context.Clientes
            .Where(c => c.Ativo)
            .Include(c => c.ContaGrafica)
                .ThenInclude(cg => cg!.Custodia)
            .ToListAsync();

    public async Task<Cliente> AddAsync(Cliente cliente)
    {
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();
        return cliente;
    }

    public async Task UpdateAsync(Cliente cliente)
    {
        _context.Clientes.Update(cliente);
        await _context.SaveChangesAsync();
    }
}

public class ContaGraficaRepository : IContaGraficaRepository
{
    private readonly AppDbContext _context;
    public ContaGraficaRepository(AppDbContext context) => _context = context;

    public async Task<ContaGrafica?> GetByClienteIdAsync(int clienteId)
        => await _context.ContasGraficas
            .Include(cg => cg.Custodia)
            .FirstOrDefaultAsync(cg => cg.ClienteId == clienteId);

    public async Task<ContaGrafica?> GetMasterAsync()
        => await _context.ContasGraficas
            .Include(cg => cg.Custodia)
            .FirstOrDefaultAsync(cg => cg.Tipo == TipoConta.MASTER);

    public async Task<ContaGrafica> AddAsync(ContaGrafica conta)
    {
        _context.ContasGraficas.Add(conta);
        await _context.SaveChangesAsync();
        return conta;
    }

    public async Task<int> GetProximoSequencialAsync()
    {
        var max = await _context.ContasGraficas
            .Where(c => c.Tipo == TipoConta.FILHOTE)
            .MaxAsync(c => (int?)c.Id);
        return (max ?? 0) + 1;
    }
}

public class CestaRepository : ICestaRepository
{
    private readonly AppDbContext _context;
    public CestaRepository(AppDbContext context) => _context = context;

    public async Task<CestaRecomendacao?> GetAtivaAsync()
        => await _context.Cestas
            .Include(c => c.Itens)
            .FirstOrDefaultAsync(c => c.Ativa);

    public async Task<CestaRecomendacao?> GetByIdAsync(int id)
        => await _context.Cestas
            .Include(c => c.Itens)
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task<List<CestaRecomendacao>> GetHistoricoAsync()
        => await _context.Cestas
            .Include(c => c.Itens)
            .OrderByDescending(c => c.DataCriacao)
            .ToListAsync();

    public async Task<CestaRecomendacao> AddAsync(CestaRecomendacao cesta)
    {
        _context.Cestas.Add(cesta);
        await _context.SaveChangesAsync();
        return cesta;
    }

    public async Task UpdateAsync(CestaRecomendacao cesta)
    {
        _context.Cestas.Update(cesta);
        await _context.SaveChangesAsync();
    }
}

public class CustodiaRepository : ICustodiaRepository
{
    private readonly AppDbContext _context;
    public CustodiaRepository(AppDbContext context) => _context = context;

    public async Task<List<CustodiaItem>> GetByContaGraficaIdAsync(int contaGraficaId)
        => await _context.CustodiaItens
            .Where(c => c.ContaGraficaId == contaGraficaId)
            .ToListAsync();

    public async Task<CustodiaItem?> GetByContaETickerAsync(int contaGraficaId, string ticker)
        => await _context.CustodiaItens
            .FirstOrDefaultAsync(c => c.ContaGraficaId == contaGraficaId && c.Ticker == ticker);

    public async Task<CustodiaItem> AddAsync(CustodiaItem item)
    {
        _context.CustodiaItens.Add(item);
        await _context.SaveChangesAsync();
        return item;
    }

    public async Task UpdateAsync(CustodiaItem item)
    {
        _context.CustodiaItens.Update(item);
        await _context.SaveChangesAsync();
    }

    public async Task RemoveAsync(CustodiaItem item)
    {
        _context.CustodiaItens.Remove(item);
        await _context.SaveChangesAsync();
    }
}

public class OrdemCompraRepository : IOrdemCompraRepository
{
    private readonly AppDbContext _context;
    public OrdemCompraRepository(AppDbContext context) => _context = context;

    public async Task<OrdemCompra?> GetByDataExecucaoAsync(DateTime data)
        => await _context.OrdensCompra
            .Include(o => o.Itens)
            .Include(o => o.Distribuicoes)
                .ThenInclude(d => d.Itens)
            .FirstOrDefaultAsync(o => o.DataExecucao.Date == data.Date);

    public async Task<OrdemCompra> AddAsync(OrdemCompra ordem)
    {
        _context.OrdensCompra.Add(ordem);
        await _context.SaveChangesAsync();
        return ordem;
    }

    public async Task UpdateAsync(OrdemCompra ordem)
    {
        _context.OrdensCompra.Update(ordem);
        await _context.SaveChangesAsync();
    }
}

public class DistribuicaoRepository : IDistribuicaoRepository
{
    private readonly AppDbContext _context;
    public DistribuicaoRepository(AppDbContext context) => _context = context;

    public async Task<Distribuicao> AddAsync(Distribuicao distribuicao)
    {
        _context.Distribuicoes.Add(distribuicao);
        await _context.SaveChangesAsync();
        return distribuicao;
    }

    public async Task<List<Distribuicao>> GetByClienteIdAsync(int clienteId)
        => await _context.Distribuicoes
            .Include(d => d.Itens)
            .Where(d => d.ClienteId == clienteId)
            .OrderByDescending(d => d.DataDistribuicao)
            .ToListAsync();
}

public class HistoricoAporteRepository : IHistoricoAporteRepository
{
    private readonly AppDbContext _context;
    public HistoricoAporteRepository(AppDbContext context) => _context = context;

    public async Task<HistoricoAporte> AddAsync(HistoricoAporte historico)
    {
        _context.HistoricoAportes.Add(historico);
        await _context.SaveChangesAsync();
        return historico;
    }

    public async Task<List<HistoricoAporte>> GetByClienteIdAsync(int clienteId)
        => await _context.HistoricoAportes
            .Where(h => h.ClienteId == clienteId)
            .OrderBy(h => h.Data)
            .ToListAsync();
}
