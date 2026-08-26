# Desafio de Microsserviços

Projeto desenvolvido como desafio técnico de microsserviços utilizando **.NET 10**, com separação de responsabilidades entre serviços de Estoque, Vendas e um API Gateway.

A solução demonstra comunicação entre APIs, autenticação e autorização com **JWT**, comunicação assíncrona utilizando **RabbitMQ** e persistência de dados com **Entity Framework Core + SQLite**.

---

## 🎯 Objetivo

Desenvolver uma arquitetura baseada em microsserviços para gerenciamento de **produtos/estoque** e **pedidos de venda**, utilizando um **API Gateway** como ponto de entrada para as requisições externas.

O fluxo principal do sistema permite:

* Consultar produtos e estoque;
* Criar pedidos;
* Consultar pedidos;
* Validar a disponibilidade de estoque;
* Atualizar o estoque após a criação de um pedido;
* Utilizar comunicação assíncrona através do RabbitMQ;
* Proteger os endpoints utilizando JWT;
* Utilizar uma chave interna para comunicação entre os microsserviços.

---

## 🏗️ Arquitetura

A solução é composta por três aplicações:

```text
                    ┌─────────────────────┐
                    │     Gateway.API     │
                    │                     │
                    │  API Gateway + JWT  │
                    └──────────┬──────────┘
                               │
                 ┌─────────────┴─────────────┐
                 │                           │
                 ▼                           ▼
        ┌─────────────────┐         ┌─────────────────┐
        │    Vendas.API   │         │   Estoque.API   │
        │                 │         │                 │
        │    Pedidos      │         │    Produtos     │
        └────────┬────────┘         └─────────────────┘
                 │
                 │ RabbitMQ
                 ▼
        ┌─────────────────────┐
        │ PedidoCriadoConsumer│
        └──────────┬──────────┘
                   │
                   │ HTTP + API Key
                   ▼
             Atualização
              do estoque
```

### Gateway.API

Responsável por atuar como ponto de entrada da aplicação.

Funções principais:

* Autenticação JWT;
* Autorização;
* Encaminhamento das requisições para os microsserviços;
* Comunicação com `Estoque.API`;
* Comunicação com `Vendas.API`;
* Repasse do token JWT para os serviços internos.

---

### Vendas.API

Responsável pelo gerenciamento dos pedidos.

Funções principais:

* Criar pedidos;
* Consultar pedidos;
* Validar disponibilidade do produto;
* Publicar eventos de pedidos criados no RabbitMQ;
* Consumir mensagens da fila;
* Solicitar atualização do estoque.

---

### Estoque.API

Responsável pelo gerenciamento dos produtos e seus respectivos estoques.

Funções principais:

* Consultar produtos;
* Consultar produto por ID;
* Criar produtos;
* Atualizar quantidade disponível em estoque;
* Validar comunicação interna através de API Key.

---

## 🔄 Fluxo de criação de um pedido

O fluxo principal funciona da seguinte maneira:

```text
1. Cliente
      │
      ▼
2. Gateway.API
      │
      ▼
3. Vendas.API
      │
      ├── Consulta o produto
      │
      ├── Valida o estoque
      │
      ├── Cria o pedido
      │
      ▼
4. RabbitMQ
      │
      ▼
5. PedidoCriadoConsumer
      │
      ▼
6. Estoque.API
      │
      ▼
7. Estoque atualizado
```

Quando um pedido é criado, uma mensagem é publicada na fila:

```text
pedidos-criados
```

O consumidor `PedidoCriadoConsumer` recebe a mensagem e:

1. Identifica o produto;
2. Consulta o estoque atual;
3. Verifica se existe quantidade suficiente;
4. Calcula o novo estoque;
5. Atualiza o estoque através da API;
6. Confirma o processamento da mensagem no RabbitMQ.

---

## 🔐 Autenticação e autorização

A aplicação utiliza **JWT (JSON Web Token)** para autenticação.

Os microsserviços utilizam os mesmos parâmetros de validação:

* Issuer: `DesafioMicroservicos`
* Audience: `DesafioMicroservicos`
* Chave de assinatura configurada na aplicação.

Os endpoints protegidos exigem um token JWT válido.

O `Gateway.API` também repassa o token recebido para os microsserviços internos.

---

## 🔑 Comunicação interna

A comunicação interna entre `Vendas.API` e `Estoque.API` utiliza uma chave específica através do header:

```text
X-Internal-Api-Key
```

A chave é configurada no `appsettings.json`:

```json
"InternalApiKey": "chave-interna-desafio-microservicos-2026"
```

Essa chave é utilizada pelo `EstoqueService` para autenticar operações internas de consulta e atualização do estoque.

> Em um ambiente de produção, essa chave não deve ser armazenada diretamente no código ou versionada no repositório. O ideal é utilizar variáveis de ambiente, Secret Manager ou outro mecanismo seguro de gerenciamento de segredos.

---

## 🐇 RabbitMQ

O RabbitMQ é utilizado para comunicação assíncrona entre os componentes.

### Fila utilizada

```text
pedidos-criados
```

O `Vendas.API` publica o evento quando um pedido é criado.

O consumidor:

```text
PedidoCriadoConsumer
```

fica responsável por receber a mensagem e processar a atualização do estoque.

A confirmação (`ACK`) da mensagem ocorre após o processamento bem-sucedido.

Em caso de erro, a mensagem pode ser reenfileirada (`NACK` com `requeue`).

---

## 🗄️ Persistência

O projeto utiliza:

* Entity Framework Core;
* SQLite;
* Migrations.

Cada microsserviço possui seu próprio banco de dados:

```text
Estoque.API
└── estoque.db

Vendas.API
└── vendas.db
```

Essa separação mantém os dados de cada domínio isolados.

---

## 📡 Principais endpoints

### Gateway.API

#### Produtos

```http
GET /api/Produtos
```

Consulta os produtos disponíveis.

```http
GET /api/Produtos/{id}
```

Consulta um produto específico.

#### Pedidos

```http
GET /api/Pedidos
```

Consulta os pedidos.

```http
GET /api/Pedidos/{id}
```

Consulta um pedido específico.

```http
POST /api/Pedidos
```

Cria um novo pedido.

---

### Estoque.API

```http
GET /api/Produtos
```

Lista os produtos.

```http
GET /api/Produtos/{id}
```

Consulta um produto.

```http
POST /api/Produtos
```

Cria um produto.

```http
PUT /api/Produtos/{id}/estoque
```

Atualiza a quantidade disponível em estoque através da comunicação interna.

---

## 🧪 Exemplo de fluxo testado

Produto inicialmente:

```json
{
  "id": 2,
  "nome": "Mouse",
  "descricao": "Mouse sem fio para computador",
  "preco": 120.0,
  "quantidadeEstoque": 12
}
```

Após a criação de um pedido:

```json
{
  "id": 9,
  "produtoId": 2,
  "quantidade": 1,
  "valorTotal": 120.0,
  "status": "Confirmado"
}
```

O estoque foi atualizado de:

```text
12 → 11
```

Esse fluxo validou a integração entre:

```text
Vendas.API
     ↓
RabbitMQ
     ↓
PedidoCriadoConsumer
     ↓
Estoque.API
```

---

## 🛠️ Tecnologias utilizadas

| Tecnologia            | Utilização               |
| --------------------- | ------------------------ |
| C#                    | Linguagem principal      |
| .NET 10               | Framework                |
| ASP.NET Core          | Desenvolvimento das APIs |
| Entity Framework Core | ORM                      |
| SQLite                | Banco de dados           |
| RabbitMQ              | Mensageria               |
| JWT                   | Autenticação             |
| HttpClient            | Comunicação entre APIs   |
| REST                  | Comunicação HTTP         |
| Git                   | Controle de versão       |
| GitHub                | Hospedagem do código     |

---

## 📁 Estrutura do projeto

```text
DesafioMicroservicos/
│
├── Estoque.API/
│   ├── Controllers/
│   │   └── ProdutosController.cs
│   ├── Data/
│   │   └── EstoqueDbContext.cs
│   ├── Migrations/
│   ├── Models/
│   │   └── Produto.cs
│   ├── Program.cs
│   ├── appsettings.json
│   └── Estoque.API.csproj
│
├── Gateway.API/
│   ├── Controllers/
│   │   └── AuthController.cs
│   ├── Program.cs
│   ├── appsettings.json
│   └── Gateway.API.csproj
│
├── Vendas.API/
│   ├── Consumers/
│   │   └── PedidoCriadoConsumer.cs
│   ├── Controllers/
│   │   └── PedidosController.cs
│   ├── Data/
│   │   └── VendasDbContext.cs
│   ├── Migrations/
│   ├── Models/
│   │   └── Pedido.cs
│   ├── Services/
│   │   ├── EstoqueService.cs
│   │   └── RabbitMqService.cs
│   ├── Program.cs
│   ├── appsettings.json
│   └── Vendas.API.csproj
│
└── DesafioMicroservicos.slnx
```

---

## ▶️ Como executar

### Pré-requisitos

* .NET 10 SDK;
* RabbitMQ em execução;
* Git.

Clone o repositório:

```bash
git clone https://github.com/rubia-brito/DesafioMicroservicos.git
```

Entre na pasta:

```bash
cd DesafioMicroservicos
```

Execute cada API em um terminal separado.

### Estoque.API

```bash
cd Estoque.API
dotnet run
```

### Vendas.API

```bash
cd Vendas.API
dotnet run
```

### Gateway.API

```bash
cd Gateway.API
dotnet run
```

As portas utilizadas atualmente são:

```text
Estoque.API → http://localhost:5065
Vendas.API  → http://localhost:5293
```

O `Gateway.API` utiliza essas APIs através dos `HttpClient` configurados em seu `Program.cs`.

---

## 🔍 Validação do projeto

O projeto foi validado através de:

* Build dos três projetos;
* Execução das APIs;
* Comunicação entre Vendas e Estoque;
* Publicação e consumo de mensagens no RabbitMQ;
* Autenticação JWT;
* Atualização de estoque;
* Persistência dos dados em SQLite;
* Verificação das dependências NuGet.

As dependências do projeto foram atualizadas e verificadas com:

```bash
dotnet list package --outdated
```

Resultado atual:

```text
Estoque.API  → nenhuma atualização
Gateway.API  → nenhuma atualização
Vendas.API   → nenhuma atualização
```

---

## 📌 Conceitos demonstrados

Este projeto demonstra conhecimentos em:

* Arquitetura de microsserviços;
* API Gateway;
* REST APIs;
* Comunicação síncrona entre serviços;
* Comunicação assíncrona;
* Mensageria com RabbitMQ;
* Event-driven communication;
* Autenticação JWT;
* Autorização;
* Entity Framework Core;
* SQLite;
* Migrations;
* Injeção de dependência;
* `HttpClient`;
* Background Services;
* Controle de versão com Git;
* GitHub.

---

## 👩‍💻 Autora

**Rúbia de Souza Brito**

Estudante de Análise e Desenvolvimento de Sistemas.

Projeto desenvolvido como parte do desafio de microsserviços da formação **Avanade**.
