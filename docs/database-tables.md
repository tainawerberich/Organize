# Tabelas do banco de dados

Este documento descreve o propósito de cada tabela do esquema do sistema de monitoramento financeiro de projetos e as principais alterações adicionadas.

## `Users`
- Armazena os usuários do sistema (contas de acesso).
- Campos principais: `Id`, `Email` (único), `Name`, `PasswordHash`, `CreatedAt`.
- Uso: autenticação, identificação do autor de lançamentos e proprietário de projetos.

## `Projects`
- Registra os projetos de pesquisa acompanhados pelo sistema.
- Campos principais: `Id`, `Title`, `Description`, `StartDate`, `EndDate`, `OwnerId`, `CreatedAt`.
- Uso: representa um projeto; `OwnerId` referencia o usuário responsável.

## `ProjectMembers`
- Vincula usuários a projetos com um papel (role dentro do projeto).
- Campos principais: `Id`, `ProjectId`, `UserId`, `Role`, `JoinedAt`.
- Uso: controla participação e permissões dentro de cada projeto (vários membros por projeto).

## `BudgetItems`
- Lista de itens orçados para um projeto (o planejado).
- Campos principais: `Id`, `ProjectId`, `Title`, `AmountPlanned`, `Category`, `Notes`, `ItemType`.
- `ItemType` classifica o item como `custeio` ou `capital` (enum no banco). Valor padrão: `custeio`.
- Uso: estruturar o orçamento por itens/categorias para comparação com o realizado.

## `Transactions`
- Registra valores realizados (despesas ou receitas) para um projeto.
- Campos principais: `Id`, `ProjectId`, `BudgetItemId` (opcional), `Amount`, `Date`, `Description`, `Type`, `RecordedById`.
- Uso: armazenar movimentos financeiros; pode ser associado a um `BudgetItem` para controlar orçado vs realizado.

## `Documents`
- Guarda metadados de arquivos relacionados ao projeto (comprovantes, relatórios, etc.).
- Campos principais: `Id`, `ProjectId`, `Filename`, `Url`, `UploadedBy`, `UploadedAt`.
- Uso: anexar evidências e documentos que suportam transações e relatórios.

## `Roles` e `UserRoles`
- `Roles`: lista de papéis do sistema (ex.: Admin, Manager, Member).
- `UserRoles`: tabela de junção entre `Users` e `Roles` (UserId, RoleId).
- Uso: controlar autorização baseada em papéis.

## `RefreshTokens`
- Armazena refresh tokens emitidos para usuários.
- Campos principais: `Id`, `UserId`, `Token`, `Expires`, `CreatedAt`, `CreatedByIp`, `RevokedAt`, `RevokedByIp`, `ReplacedByToken`, `IsRevoked`.
- Uso: gerenciamento seguro de refresh tokens (revogação, expiração) para autenticação JWT.

### Observações
- As chaves estrangeiras garantem integridade referencial entre tabelas.
- `Amount` e `AmountPlanned` usam tipo decimal com precisão adequada (ex.: `DECIMAL(18,2)`).
- `BudgetItems.ItemType` é mapeado como enum no MySQL (`'custeio','capital'`) e possui valor padrão `custeio`.
- Não foi adicionada coluna de `Currency` conforme solicitado.

--
Documento atualizado automaticamente.
