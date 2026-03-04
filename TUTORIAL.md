# SmartPortfolio — Passo a Passo

## Pré-Requisitos

1. Docker rodando: `docker compose up -d`
2. API rodando: `.\run.ps1` (ou `dotnet run --project src/CompraProgramada.API`)
3. Swagger UI: abra **http://localhost:5000/swagger** no navegador

> Todos os comandos abaixo podem ser executados via Swagger UI (clique \"Try it out\") ou via terminal.

---

## Passo 1 — Cadastrar a Cesta Top Five

A cesta define as 5 ações recomendadas e o percentual de cada uma. **Obrigatório antes de qualquer compra.**

```
POST http://localhost:5000/api/admin/cesta
```

```json
{
  "nome": "Top Five Marco 2026",
  "itens": [
    { "ticker": "PETR4", "percentual": 30 },
    { "ticker": "VALE3", "percentual": 25 },
    { "ticker": "ITUB4", "percentual": 20 },
    { "ticker": "BBDC4", "percentual": 15 },
    { "ticker": "WEGE3", "percentual": 10 }
  ]
}
```

> ⚠️ A soma dos percentuais **deve ser exatamente 100%** e deve ter **exatamente 5 ativos**.

---

## Passo 2 — Cadastrar Clientes

Cadastre quantos clientes quiser. Cada um precisa de CPF único e valor mensal ≥ R$ 100.

```
POST http://localhost:5000/api/clientes/adesao
```

**Cliente 1 — João (R$ 3.000/mês):**
```json
{
  "nome": "Joao da Silva",
  "cpf": "12345678901",
  "email": "joao@email.com",
  "valorMensal": 3000
}
```

**Cliente 2 — Maria (R$ 6.000/mês):**
```json
{
  "nome": "Maria Santos",
  "cpf": "98765432100",
  "email": "maria@email.com",
  "valorMensal": 6000
}
```

> O sistema cria automaticamente uma **conta gráfica filhote** para cada cliente.

---

## Passo 3 — Executar a Compra Programada

O Motor de Compra consolida os aportes de todos os clientes, compra ações na B3 e distribui proporcionalmente.

```
POST http://localhost:5000/api/motor/executar-compra
```

```json
{
  "dataReferencia": "2026-02-25"
}
```

**O que acontece internamente:**
1. Calcula 1/3 do valor mensal de cada cliente (João: R$ 1.000, Maria: R$ 2.000)
2. Consolida tudo: R$ 3.000 total
3. Busca cotações no arquivo COTAHIST da B3
4. Calcula quantidades: `TRUNCAR(valor_ativo / cotação)`
5. Separa em lote padrão (≥100) e fracionário (1-99)
6. Distribui proporcionalmente para cada cliente
7. Calcula IR Dedo-Duro (0,005%) e publica no Kafka
8. Resíduos ficam na conta master

> As datas válidas de compra são: dia **5, 15 e 25** de cada mês (ou próximo dia útil).

---

## Passo 4 — Consultar Carteira de um Cliente

Veja a posição atualizada com P/L (lucro/prejuízo) e composição percentual.

```
GET http://localhost:5000/api/clientes/1/carteira
```

**Resposta mostra:**
- Quantidade de cada ação
- Preço médio de compra
- Cotação atual (do arquivo COTAHIST)
- P/L por ativo e total
- Composição percentual da carteira

---

## Passo 5 — Consultar Rentabilidade Detalhada

```
GET http://localhost:5000/api/clientes/1/rentabilidade
```

Mostra histórico de aportes, evolução da carteira e rentabilidade acumulada.

---

## Passo 6 — Alterar Valor Mensal

```
PUT http://localhost:5000/api/clientes/1/valor-mensal
```

```json
{
  "novoValorMensal": 6000
}
```

> Valor mínimo: R$ 100. O novo valor será aplicado na próxima compra.

---

## Passo 7 — Executar Mais Compras (dias 5 e 15)

O sistema divide o valor mensal em 3 parcelas (dias 5, 15, 25).

```json
{ "dataReferencia": "2026-03-05" }
```
```json
{ "dataReferencia": "2026-03-15" }
```
```json
{ "dataReferencia": "2026-03-25" }
```

> Cada data só pode ser executada **uma vez** (idempotência).

---

## Passo 8 — Alterar a Cesta (Dispara Rebalanceamento)

Trocar um ativo da cesta dispara **rebalanceamento automático** para todos os clientes.

```
POST http://localhost:5000/api/admin/cesta
```

```json
{
  "nome": "Top Five Abril 2026",
  "itens": [
    { "ticker": "PETR4", "percentual": 30 },
    { "ticker": "VALE3", "percentual": 25 },
    { "ticker": "ITUB4", "percentual": 20 },
    { "ticker": "ABEV3", "percentual": 15 },
    { "ticker": "WEGE3", "percentual": 10 }
  ]
}
```

> Neste exemplo, **BBDC4 saiu e ABEV3 entrou**. O sistema vende BBDC4 de todos os clientes e compra ABEV3 com o valor obtido. Se houver lucro na venda > R$ 20k/mês → 20% de IR é publicado no Kafka.

---

## Passo 9 — Consultar Conta Master (Resíduos)

```
GET http://localhost:5000/api/admin/conta-master/custodia
```

Mostra as ações residuais que sobram após a distribuição e serão descontadas na próxima compra.

---

## Passo 10 — Saída do Produto

O cliente sai do programa mas **mantém suas ações na custódia**.

```
POST http://localhost:5000/api/clientes/1/saida
```

> O cliente para de receber novas compras, mas sua posição existente não é vendida.

---

## Passo 11 — Histórico de Cestas

```
GET http://localhost:5000/api/admin/cesta/historico
```

Mostra todas as cestas (ativas e desativadas) com seus ativos e datas.

---

## Monitorar Eventos IR no Kafka

Acesse **http://localhost:8080** (Kafka UI) para ver as mensagens publicadas:

| Tópico | Conteúdo |
|---|---|
| `ir-dedo-duro` | IR de 0,005% sobre cada operação de compra |
| `ir-venda` | IR de 20% sobre lucro em vendas (rebalanceamento) |

---

## Resumo dos Endpoints

| # | Método | Endpoint | Passo |
|---|---|---|---|
| 1 | `POST` | `/api/admin/cesta` | Cadastrar/alterar cesta |
| 2 | `POST` | `/api/clientes/adesao` | Cadastrar cliente |
| 3 | `POST` | `/api/motor/executar-compra` | Executar compra |
| 4 | `GET` | `/api/clientes/{id}/carteira` | Consultar carteira |
| 5 | `GET` | `/api/clientes/{id}/rentabilidade` | Rentabilidade |
| 6 | `PUT` | `/api/clientes/{id}/valor-mensal` | Alterar aporte |
| 7 | `POST` | `/api/clientes/{id}/saida` | Sair do produto |
| 8 | `GET` | `/api/admin/cesta/atual` | Cesta ativa |
| 9 | `GET` | `/api/admin/cesta/historico` | Histórico cestas |
| 10 | `GET` | `/api/admin/conta-master/custodia` | Resíduos master |

---

## Tutorial Kafka — Como Funciona no Sistema

### O que é o Kafka neste projeto?

O Kafka funciona como um **sistema de mensageria** para eventos fiscais (IR). Quando o Motor de Compra ou o Rebalanceamento executa, as informações de imposto de renda são publicadas em **tópicos Kafka** para que outros sistemas (contabilidade, Receita Federal, etc.) possam consumir.

### Tópicos utilizados

| Tópico | Quando é publicado | Conteúdo |
|---|---|---|
| `ir-dedo-duro` | A cada operação de **compra** (Passo 3) | IR de 0,005% sobre o valor de cada compra por cliente |
| `ir-venda` | Quando há **venda** no rebalanceamento (Passo 8) | IR de 20% sobre lucro líquido (se vendas > R$ 20k/mês) |

---

### Kafka UI — Interface Visual (http://localhost:8080)

#### 1. Tela inicial — Dashboard

Ao acessar **http://localhost:8080**, você verá:
- **Cluster: local** — o cluster Kafka local
- **Brokers: 1** — um broker rodando
- **Topics** — link para ver os tópicos

#### 2. Ver os tópicos

1. Clique em **"Topics"** no menu lateral esquerdo
2. Você verá os tópicos criados automaticamente:
   - `ir-dedo-duro`
   - `ir-venda`

> Os tópicos são criados automaticamente quando a API publica a primeira mensagem (configuração `KAFKA_AUTO_CREATE_TOPICS_ENABLE: true`).

#### 3. Ver mensagens de um tópico

1. Clique no nome do tópico (ex: `ir-dedo-duro`)
2. Clique na aba **"Messages"**
3. Você verá cada mensagem com:
   - **Offset** — número sequencial da mensagem
   - **Key** — identificador único (UUID)
   - **Timestamp** — data/hora
   - **Value** — o JSON com os dados do IR

#### 4. Exemplo de mensagem `ir-dedo-duro`

Após executar o Passo 3 (compra), cada operação gera uma mensagem assim:

```json
{
  "tipo": "IR_DEDO_DURO",
  "clienteId": 1,
  "cpf": "12345678901",
  "ticker": "PETR4",
  "tipoOperacao": "COMPRA",
  "quantidade": 8,
  "precoUnitario": 35.80,
  "valorOperacao": 286.40,
  "aliquota": 0.00005,
  "valorIR": 0.01,
  "dataOperacao": "2026-02-25"
}
```

> **Cálculo**: R$ 286,40 × 0,005% = R$ 0,01 (arredondado para 2 casas)

#### 5. Exemplo de mensagem `ir-venda`

Após o Passo 8 (rebalanceamento que envolve vendas):

```json
{
  "tipo": "IR_VENDA",
  "clienteId": 1,
  "cpf": "12345678901",
  "mesReferencia": "2026-03",
  "totalVendasMes": 1520.00,
  "lucroLiquido": 120.50,
  "aliquota": 0,
  "valorIR": 0,
  "dataCalculo": "2026-03-04"
}
```

> **Regra**: Se total de vendas no mês ≤ R$ 20.000 → **IR = R$ 0** (isento)
> Se total > R$ 20.000 e há lucro → **IR = 20% sobre o lucro**

---

### Kafka via Terminal (Comandos CLI)

Se preferir usar o terminal em vez do Kafka UI:

#### Listar tópicos
```powershell
docker exec smartportfolio-kafka kafka-topics --list --bootstrap-server localhost:29092
```

#### Consumir mensagens do tópico `ir-dedo-duro` (desde o início)
```powershell
docker exec smartportfolio-kafka kafka-console-consumer --topic ir-dedo-duro --from-beginning --bootstrap-server localhost:29092
```

> Pressione `Ctrl+C` para parar de consumir.

#### Consumir mensagens do tópico `ir-venda`
```powershell
docker exec smartportfolio-kafka kafka-console-consumer --topic ir-venda --from-beginning --bootstrap-server localhost:29092
```

#### Ver detalhes de um tópico
```powershell
docker exec smartportfolio-kafka kafka-topics --describe --topic ir-dedo-duro --bootstrap-server localhost:29092
```

#### Produzir uma mensagem manualmente (para testes)
```powershell
docker exec -it smartportfolio-kafka kafka-console-producer --topic ir-dedo-duro --bootstrap-server localhost:29092
```
> Digite o JSON e pressione Enter para enviar. `Ctrl+C` para sair.

---

### Fluxo Kafka passo a passo

```
1. Você executa POST /api/motor/executar-compra
                    ↓
2. MotorCompraService calcula distribuição
                    ↓
3. Para cada (cliente × ativo), calcula IR dedo-duro
                    ↓
4. KafkaProducerService.PublicarIRDedoDuroAsync()
                    ↓
5. Mensagem JSON → tópico "ir-dedo-duro" no Kafka
                    ↓
6. Kafka UI (http://localhost:8080) mostra a mensagem
```

```
1. Você altera a cesta POST /api/admin/cesta
                    ↓
2. RebalanceamentoService vende ativos removidos
                    ↓
3. Calcula IR sobre vendas (regra dos R$ 20k)
                    ↓
4. KafkaProducerService.PublicarIRVendaAsync()
                    ↓
5. Mensagem JSON → tópico "ir-venda" no Kafka
                    ↓
6. Kafka UI mostra a mensagem
```
