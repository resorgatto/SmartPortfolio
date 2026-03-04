# SmartPortfolio — Sistema de Compra Programada de Ações

## Visão Geral

Sistema de compra programada de ações que permite clientes aderirem a um plano de investimento recorrente em uma carteira recomendada **"Top Five"** (5 ações definidas pela equipe de Research). O cliente define um valor mensal de aporte e o sistema automaticamente executa compras consolidadas, distribui ativos proporcionalmente, calcula IR e gerencia rebalanceamentos.

---

## Stack Tecnológica

| Componente | Tecnologia |
|---|---|
| **Backend** | .NET 8 (C#) |
| **Banco de Dados** | MySQL 8.0 |
| **Mensageria** | Apache Kafka (Confluent) |
| **API** | REST com Swagger/OpenAPI |
| **Cotações** | Arquivo COTAHIST da B3 |
| **Containerização** | Docker Compose |
| **Testes** | xUnit + FluentAssertions + Moq |

---

## Arquitetura

O projeto segue **Clean Architecture** com 4 camadas:

```
src/
├── CompraProgramada.Domain/          # Entidades, Enums, Interfaces (sem dependências externas)
├── CompraProgramada.Application/     # Services, DTOs, Use Cases
├── CompraProgramada.Infrastructure/  # EF Core (MySQL), Kafka, Parser COTAHIST
└── CompraProgramada.API/             # Controllers REST, Swagger, DI
tests/
├── CompraProgramada.UnitTests/       # 38 testes unitários
└── CompraProgramada.IntegrationTests/ # Testes de integração
```

### Decisões Técnicas

- **Clean Architecture + DDD**: Separação clara de responsabilidades. Regras de negócio encapsuladas nas entidades do domínio (preço médio, IR dedo-duro, validação de cesta).
- **TRUNCAR em vez de arredondar**: Conforme especificação, todas as quantidades de ações usam truncamento (`Math.Truncate`).
- **Lote Padrão vs. Fracionário**: Separação automática — ≥100 ações em lotes (ticker normal), 1-99 em fracionário (ticker + "F").
- **Custódia Master**: Resíduos mantidos e descontados na próxima compra.
- **IR Dedo-Duro**: 0,005% publicado no Kafka por operação.
- **Rebalanceamento**: Disparo automático ao alterar cesta; verificação de desvio com limiar de 5pp.

---

## Como Rodar

### Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/products/docker-desktop/) e Docker Compose

### 1. Subir infraestrutura (MySQL + Kafka)

```bash
docker compose up -d
```

Aguarde ~30 segundos para MySQL e Kafka estabilizarem. Verifique:

```bash
docker compose ps
```

### 2. Rodar a aplicação

```bash
.\run.ps1
```

Ou diretamente:

```bash
dotnet run --project src/CompraProgramada.API
```

A API estará disponível em:
- **Swagger UI**: http://localhost:5000/swagger
- **API Base**: http://localhost:5000/api

> O banco será criado automaticamente (auto-migration) na primeira execução.

### 3. Rodar os testes

```bash
dotnet test tests/CompraProgramada.UnitTests/ --verbosity normal
```

### 4. Kafka UI (opcional)

Para monitorar mensagens IR no Kafka:
- http://localhost:8080

---

## Endpoints da API

### Cliente

| Método | Endpoint | Descrição |
|---|---|---|
| `POST` | `/api/clientes/adesao` | Aderir ao produto |
| `POST` | `/api/clientes/{id}/saida` | Sair do produto (mantém custódia) |
| `PUT` | `/api/clientes/{id}/valor-mensal` | Alterar aporte mensal |
| `GET` | `/api/clientes/{id}/carteira` | Consultar carteira com P/L |
| `GET` | `/api/clientes/{id}/rentabilidade` | Rentabilidade detalhada |

### Administração

| Método | Endpoint | Descrição |
|---|---|---|
| `POST` | `/api/admin/cesta` | Cadastrar/alterar cesta Top Five |
| `GET` | `/api/admin/cesta/atual` | Consultar cesta ativa |
| `GET` | `/api/admin/cesta/historico` | Histórico de cestas |
| `GET` | `/api/admin/conta-master/custodia` | Resíduos na conta master |

### Motor de Compra

| Método | Endpoint | Descrição |
|---|---|---|
| `POST` | `/api/motor/executar-compra` | Executar compra programada |

---

## Fluxo de Teste Sugerido (via Swagger)

1. **Cadastrar 2 clientes** com aportes de R$ 3.000 e R$ 6.000
2. **Cadastrar cesta Top Five** (PETR4 30%, VALE3 25%, ITUB4 20%, BBDC4 15%, WEGE3 10%)
3. **Executar compra** com data "2026-02-25"
4. **Consultar carteira** de cada cliente
5. **Alterar cesta** (trocar BBDC4 por ABEV3) → rebalanceamento automático
6. **Verificar tópicos Kafka** no Kafka UI

---

## Regras de Negócio Implementadas

O sistema implementa **70 regras de negócio**, incluindo:

- **Motor de Compra**: Execução nos dias 5, 15, 25 (ou próximo dia útil)
- **Distribuição proporcional**: TRUNCAR(proporção × quantidade total)
- **Preço Médio**: Recalculado a cada compra, inalterado em vendas
- **Lote Padrão vs Fracionário**: ≥100 em lotes, resto em fracionário
- **IR Dedo-Duro**: 0,005% sobre cada operação → tópico Kafka `ir-dedo-duro`
- **IR Vendas**: Isenção até R$ 20k/mês; 20% sobre lucro acima do limite → tópico `ir-venda`
- **Rebalanceamento**: Por mudança de cesta e por desvio de proporção (5pp)

---

## Testes

| Categoria | Quantidade | Cobertura |
|---|---|---|
| Preço Médio (RN-041 a RN-044) | 9 testes | ✅ |
| Cesta Validação (RN-014 a RN-016) | 4 testes | ✅ |
| IR Dedo-Duro (RN-053) | 3 testes | ✅ |
| Lote/Fracionário (RN-031 a RN-033) | 4 testes | ✅ |
| Cliente (RN-001 a RN-013) | 5 testes | ✅ |
| Datas de Compra (RN-020 a RN-022) | 7 testes | ✅ |
| Parser COTAHIST | 6 testes | ✅ |
| **Total** | **38 testes** | **100% aprovados** |

---

## Modelo de Dados

O sistema possui **10 tabelas**:

- `clientes` — Dados cadastrais e valor de aporte
- `contas_graficas` — Contas master e filhotes
- `cestas_recomendacao` — Cestas Top Five (ativa/inativas)
- `itens_cesta` — Ativos e percentuais de cada cesta
- `custodia_itens` — Posição de ativos por conta
- `ordens_compra` — Registro de compras consolidadas
- `itens_ordem_compra` — Detalhes (lote padrão/fracionário)
- `distribuicoes` — Alocação de ativos aos clientes
- `itens_distribuicao` — Ativos distribuídos com IR dedo-duro
- `historico_aportes` — Histórico de contribuições

---

## Cotações (COTAHIST)

O sistema lê arquivos COTAHIST da B3 da pasta `cotacoes/`. Um arquivo de exemplo está incluído:

```
cotacoes/COTAHIST_D20260225.TXT
```

Para usar cotações reais, baixe de:
https://www.b3.com.br/pt_br/market-data-e-indices/servicos-de-dados/market-data/historico/mercado-a-vista/cotacoes-historicas/
