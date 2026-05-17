# 📄 Textract Document Processor - OCR Serverless com .NET

Pipeline serverless para extração de texto de PDFs e imagens usando Amazon Textract, Lambda e S3.

---

## 🎯 Objetivo

Construir uma solução event-driven que processa automaticamente documentos enviados ao S3, extraindo o texto via OCR sem gerenciar nenhuma infraestrutura.

---

## 🏗️ Arquitetura

```
+------------------+        +------------------------+        +-------------------+
|   S3 Bucket      |   ---> |  AWS Lambda Function    |   ---> |   AWS Textract    |
| (PDF Upload)     |        |  (Triggered by S3 Event)|        |   (Extract Text)  |
+------------------+        +------------------------+        +-------------------+
                                        |                                   |
                                        v                                   v
                              +-------------------+         +--------------------+
                              |  Store Extracted  |         |  Process Further   |
                              |      Text         |         |  (Store, Analyze)  |
                              +-------------------+         +--------------------+
```

**Fluxo:**
1. PDF ou imagem é enviado ao S3
2. S3 dispara evento que aciona o Lambda
3. Lambda chama o Textract passando a referência do arquivo
4. Textract extrai o texto e retorna os blocos detectados
5. Lambda loga o texto extraído no CloudWatch

---

## 🚀 Deploy

### 1. Criar IAM Role

**IAM → Roles → Create role**
- Trusted entity: **Lambda**
- Policies:
  - `AWSLambdaBasicExecutionRole`
  - `AmazonTextractFullAccess`
  - `AmazonS3ReadOnlyAccess`
- Role name: `textract-lambda-role`

### 2. Criar bucket S3

```bash
aws s3 mb s3://textract-documents-fernando --region us-east-1
```

### 3. Deploy do Lambda

```bash
export DOTNET_ROOT=$HOME/.dotnet
export PATH=$PATH:$HOME/.dotnet:$HOME/.dotnet/tools

cd src/TextractProcessor
dotnet-lambda deploy-function textract-document-processor \
  --function-role textract-lambda-role \
  --region us-east-1
```

### 4. Configurar trigger S3

**S3 → bucket → Properties → Event notifications → Create event notification**
- Event types: **PUT**
- Destination: Lambda → `textract-document-processor`

---

## 🧪 Teste

Faz upload de um PDF ou imagem com texto no bucket:

```bash
aws s3 cp documento.pdf s3://textract-documents-fernando/ --region us-east-1
```

Verifica os logs no CloudWatch:

**CloudWatch → Log groups → `/aws/lambda/textract-document-processor`**

---

## 🔑 Pontos-Chave

### Amazon Textract
- **DetectDocumentText** - Extrai texto simples (palavras e linhas)
- **AnalyzeDocument** - Extrai tabelas, formulários e key-value pairs
- **StartDocumentTextDetection** - Modo assíncrono para documentos multi-página
- Retorna **Blocks** com tipo, texto, confiança e bounding box

### Block Types
| Tipo | Descrição |
|------|-----------|
| `PAGE` | Representa cada página |
| `LINE` | Linha completa de texto |
| `WORD` | Palavra individual com coordenadas |
| `TABLE` / `CELL` | Dados tabulares |
| `KEY_VALUE_SET` | Campos de formulário |

### Limitações
- API síncrona: apenas **1 página** por vez
- Para PDFs multi-página: usar `StartDocumentTextDetection` (assíncrono)

---

## 📊 Custos AWS

- **Textract:** 1.000 páginas/mês grátis (primeiros 3 meses)
- Depois: $1.50 por 1.000 páginas (DetectDocumentText)
- **Lambda + S3:** dentro do free tier para uso de estudo

---

## 🛠️ Tecnologias

- **.NET 8** - Runtime do Lambda
- **AWSSDK.Textract** - Cliente Textract
- **AWSSDK.S3** - Cliente S3
- **Amazon.Lambda.S3Events** - Contratos do evento S3

---

## 📚 Aprendizados

✅ Criar pipeline serverless event-driven  
✅ Configurar trigger S3 → Lambda  
✅ Usar Amazon Textract para OCR  
✅ Processar blocos de texto retornados pelo Textract  
✅ Logar resultados no CloudWatch  
✅ Entender limitações da API síncrona vs assíncrona
