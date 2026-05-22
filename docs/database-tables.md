# Tabelas do banco de dados

Este documento descreve de forma concisa o propósito de cada tabela do schema do sistema de monitoramento financeiro de projetos.

## `Users`
- Armazena os usuários do sistema (contas de acesso).
- Campos principais: `Id`, `Email` (único), `Name`, `PasswordHash`, `CreatedAt`.
- Uso: autenticação, identificação do autor de lançamentos e proprietário de projetos.

## `Projects`
- Registra os projetos de pesquisa acompanhados pelo sistema.
- Campos principais: `Id`, `Title`, `Description`, `StartDate`, `EndDate`, `OwnerId`, `CreatedAt`.
- Uso: representa um projeto; `OwnerId` referencia o usuário responsável.

## `ProjectMembers`
- Vincula usuários a projetos com um papel (role).
- Campos principais: `Id`, `ProjectId`, `UserId`, `Role`, `JoinedAt`.
- Uso: controla participação e permissões dentro de cada projeto (vários membros por projeto).

## `BudgetItems`
- Lista de itens orçados para um projeto (o planejado).
- Campos principais: `Id`, `ProjectId`, `Title`, `AmountPlanned`, `Category`, `Notes`.
- Uso: estruturar o orçamento por itens/categorias para comparação com o realizado.

## `Transactions`
- Registra valores realizados (despesas ou receitas) para um projeto.
- Campos principais: `Id`, `ProjectId`, `BudgetItemId` (opcional), `Amount`, `Date`, `Description`, `Type`, `RecordedById`.
- Uso: armazenar movimentos financeiros; pode ser associado a um `BudgetItem` para controlar orçado vs realizado.

## `Documents`
- Guarda metadados de arquivos relacionados ao projeto (comprovantes, relatórios, etc.).
- Campos principais: `Id`, `ProjectId`, `Filename`, `Url`, `UploadedBy`, `UploadedAt`.
- Uso: anexar evidências e documentos que suportam transações e relatórios.

### Observações
- As chaves estrangeiras garantem integridade referencial entre tabelas.
- `Amount` e `AmountPlanned` devem usar tipo decimal com precisão adequada (ex.: `DECIMAL(18,2)`).

--
Documento gerado automaticamente.
