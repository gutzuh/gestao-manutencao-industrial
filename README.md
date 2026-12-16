# Gestão de Manutenção Industrial

MVP CMMS para registrar ativos, acompanhar ordens de serviço corretivas e consultar indicadores operacionais. Implementado em C# com ASP.NET Core Minimal API, Entity Framework Core e PostgreSQL.

## Funcionalidades

- Cadastro e consulta de ativos industriais.
- Abertura de ordens de serviço vinculadas a um ativo, com prioridade, descrição da falha e técnico responsável.
- Transição explícita de estado: `Open` → `InProgress` → `Completed` ou `Cancelled`; conclusão registra causa, ação executada e horário.
- Histórico de ordens por ativo.
- Indicadores básicos por período: ordens concluídas, MTTR e MTBF aproximado, com definições documentadas.
- Documentação OpenAPI em `/swagger` e dados fictícios para demonstração.

## Stack

.NET 8, C# 12, ASP.NET Core Minimal APIs, EF Core 8, Npgsql, PostgreSQL e xUnit (testes de domínio).

## Executar

Requer Docker Engine e Docker Compose:

```sh
docker compose up --build
```

- Painel web: `http://localhost:8070`
- API: `http://localhost:8070/api/...`
- Swagger: `http://localhost:8070/swagger`
- PostgreSQL local: porta `5440`

A aplicação cria o schema de demonstração e insere dados fictícios se a tabela de ativos estiver vazia. Os dados persistem no volume `maintenance_data`.

## Endpoints

```text
GET    /health
GET    /api/assets
POST   /api/assets
GET    /api/assets/{id}/work-orders
GET    /api/work-orders?status=Open
POST   /api/work-orders
PATCH  /api/work-orders/{id}/status
GET    /api/metrics?from=2026-01-01T00:00:00Z&to=2026-12-31T23:59:59Z
```

Exemplo de abertura:

```json
{"assetId":1,"title":"Inspeção do conjunto","description":"Ruído fora do padrão","priority":"High","assignedTo":"Equipe A"}
```

Para concluir, envie `{"status":"Completed","failureCause":"Desgaste","actionTaken":"Substituição do rolamento"}` para o endpoint de estado. Apenas ordens em andamento podem ser concluídas; somente ordens abertas podem ser canceladas.

## Indicadores e limites

- **MTTR:** média entre `startedAt` e `completedAt` das ordens concluídas no intervalo, em horas. Inclui apenas ordens corretivas com os dois horários.
- **MTBF aproximado:** horas totais do intervalo dividido pelo número de ordens corretivas concluídas nele. Não substitui MTBF baseado em horas reais de operação do ativo.
- Este MVP não inclui login/autorização, estoque de peças, calendário preventivo, auditoria imutável nem integração com PLC/SCADA. Use apenas dados fictícios; não exponha sem controles de segurança.
