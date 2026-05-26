# Optical Phase Scrambling — Cryptographic FFT Lab

Sistema de criptografia óptica baseado em **embaralhamento da fase espectral** via Transformada Discreta de Fourier 2D, implementado **100% do zero em C#** seguindo as restrições de codificação da **NASA JPL (Power of 10)**.

Projeto acadêmico desenvolvido para a disciplina de Processamento Digital de Sinais — Centro Universitário Senac.

---

## ✨ Recursos

- **Motor matemático puro:** DFT 2D separável `O(N³)` implementada sem bibliotecas matemáticas externas, sem `System.Numerics.Complex`, sem LINQ
- **Alocação estática JPL:** todos os buffers são pré-alocados nos construtores; zero alocação dinâmica no hot path
- **Embaralhamento de fase com simetria hermitiana 2D** garantindo reconstrução real
- **Dois modos de chave:**
  - Senha de texto derivada por **FNV-1a 64-bit + LCG** (implementados à mão)
  - Arquivo binário `.key` com alta entropia
- **Pacote `.fft` transportável:** exporte a imagem cifrada e descriptografe em outro computador apenas com a chave
- **Dashboard de telemetria:** 5 visualizações simultâneas (Original, Magnitude log, Fase, Cifrada, Recuperada), console com timestamps coloridos, três histogramas comparativos, métricas MSE/PSNR ao vivo
- **Visualizador de zoom:** clique duplo em qualquer painel para abrir em tela grande, dar zoom (mouse wheel ou botões) e salvar como PNG/BMP/JPG
- **Suite de testes matemáticos automatizada** validando round-trip, falha criptográfica, simetria hermitiana, casos de borda

---

## 📋 Requisitos

| Requisito | Versão mínima |
|---|---|
| **Sistema operacional** | Windows 10 (64-bit) ou superior |
| **.NET SDK** | .NET 8.0 ou superior |
| **PowerShell** | 5.1+ (já vem no Windows) |
| **RAM** | 512 MB livres |
| **Espaço em disco** | 200 MB |

> **Não precisa de Visual Studio.** O script `run.ps1` faz tudo automaticamente via .NET CLI.

---

## 🚀 Como rodar (caminho rápido)

1. **Baixe** ou clone este repositório:
   ```powershell
   git clone https://github.com/SEU-USUARIO/optical-phase-scrambling.git
   cd optical-phase-scrambling
   ```

2. **Duplo-clique** no arquivo `run.bat` (Windows Explorer) ou rode no terminal:
   ```powershell
   .\run.bat
   ```

3. O script vai automaticamente:
   - ✅ Verificar se você tem o .NET 8 SDK (e abrir a página de download caso não tenha)
   - ✅ Restaurar dependências NuGet
   - ✅ Compilar os 4 projetos
   - ✅ Rodar a bateria de testes matemáticos
   - ✅ Abrir a interface gráfica

---

## 🔧 Como rodar (modo manual)

Se preferir controle total, rode cada etapa separadamente:

```powershell
# 1. Restaurar pacotes
dotnet restore FFT.PhaseScrambling.sln

# 2. Compilar
dotnet build FFT.PhaseScrambling.sln -c Debug

# 3. Rodar os testes matemáticos
dotnet run --project FFT.Tests

# 4. Abrir a interface gráfica
dotnet run --project FFT.UI
```

---

## 🏗️ Arquitetura

```
FFT.UI ──────► FFT.Imaging ──┐
   │                          ├──► FFT.Core (zero dependências de UI ou bibliotecas externas)
   └──────────────────────────┘                   │
                                                  └──► FFT.Tests
```

### `FFT.Core` — Motor matemático puro (regra JPL)

| Arquivo | Responsabilidade |
|---|---|
| `PureDiscreteFourierTransform.cs` | DFT 1D com tabelas trigonométricas pré-computadas |
| `DiscreteFourierTransform2D.cs` | DFT 2D separável (row→col, complexidade `O(N³)`) |
| `KeyDerivation.cs` | Hash FNV-1a 64-bit + LCG + simetria hermitiana 2D |
| `PhaseScrambler.cs` | Decomposição polar, soma de offset, recomposição retangular |
| `IntegrityEvaluator.cs` | MSE e PSNR em ponto flutuante duplo |
| `ProcessingPipeline.cs` | Orquestrador com buffers compartilhados pré-alocados |
| `ScrambledPackage.cs` | Serialização binária do pacote `.fft` |
| `ProcessingState.cs` | `struct` de progresso (zero heap) |

### `FFT.Imaging` — Adaptador de bitmap

- `BitmapAdapter.cs`: conversão Bitmap ↔ `double[]` usando `LockBits` com bloco `unsafe`
- `SpectrumRenderer.cs`: magnitude logarítmica + `fftshift` + visualização de fase

### `FFT.UI` — Dashboard WinForms

- `MainForm.cs`: layout em cards com seções (Visualização, Controles, Métricas, Console, Histogramas)
- `Theme.cs`: paleta de cores e tipografia centralizadas
- `CardPanel.cs`: painéis arredondados com borda
- `LogConsole.cs`: terminal estilo VS Code com timestamps coloridos
- `ZoomViewer.cs`: visualizador modal com zoom (mouse wheel, drag, salvar)
- `HistogramPanel.cs`: histograma com 48 bins, eixos e estatísticas

### `FFT.Tests` — Validação automatizada

Cinco testes de regressão cobrindo:
- Round-trip com senha (PSNR esperado > 100 dB)
- Round-trip com arquivo `.key`
- Falha criptográfica com senha errada (PSNR esperado < 25 dB)
- Caso de borda: imagem uniforme
- Verificação direta da simetria hermitiana 2D

---

## 🧪 Como usar a interface

### Fluxo básico (mesmo computador)

1. Clique em **Carregar imagem** e escolha um `.bmp`, `.png` ou `.jpg`
2. Digite uma **senha** (ou selecione **Arquivo .key**)
3. Clique em **Cifrar** — espere alguns segundos enquanto a DFT roda
4. Os painéis Magnitude, Fase e Imagem Cifrada aparecem
5. Clique em **Decifrar** — o painel Recuperada aparece + MSE/PSNR
6. Mude a senha para algo errado e clique em **Decifrar** de novo: o PSNR despenca para ~5 dB

### Fluxo de transporte (dois computadores)

**No computador A (emissor):**
1. Cifre a imagem normalmente
2. Clique em **Exportar .fft** — salva um arquivo `imagem_cifrada.fft`
3. Envie ao computador B **apenas o arquivo `.fft`** e a chave (senha ou `.key`) por canal seguro

**No computador B (receptor):**
1. Clique em **Importar .fft** e selecione o arquivo recebido
2. Digite a mesma senha (ou carregue o mesmo `.key`)
3. Clique em **Decifrar** — a imagem original é recuperada

### Visualização avançada

- **Duplo-clique** em qualquer painel de imagem → abre janela grande
- **Roda do mouse** → zoom in/out
- **Botão Ajustar** → encaixa na janela
- **Botão 100%** → tamanho original (1 pixel da imagem = 1 pixel da tela)
- **Botão Salvar como...** → exporta como PNG/BMP/JPG

---

## 📊 Métricas esperadas

| Cenário | PSNR esperado | Interpretação |
|---|---|---|
| Cifrar + Decifrar com chave **correta** | `> 280 dB` ou `∞` | Reconstrução numericamente exata (limitada apenas por ponto flutuante) |
| Cifrar + Decifrar com chave **errada** | `< 10 dB` | Sinal completamente destruído, ruído visual |
| Assimetria hermitiana | `< 1e-12` | Garantia matemática de que IDFT produz sinal real |

---

## ⚠️ Limitações conhecidas

- **Tamanho fixo da imagem:** `128 × 128` pixels. Imagens maiores são redimensionadas automaticamente. (A constante `ImageSize` em `MainForm.cs` pode ser alterada, mas tempos sobem com `N³`.)
- **Tempo de processamento:** ~2-5 segundos por etapa (DFT 2D pura `O(N³)`). Esta lentidão é **proposital e didática** — demonstra o custo computacional real da equação clássica antes da invenção da FFT (`O(N log N)`).
- **LCG não é criptograficamente seguro:** vulnerável a ataques de hiperplanos de Marsaglia (Reeds, 1977). Para uso real, substitua por ChaCha20 ou AES-CTR. Em modo arquivo `.key` essa limitação é mitigada.
- **Apenas Windows:** depende de `System.Drawing.Common` e `System.Windows.Forms`.

---

## 🎓 Fundamentação teórica

O sistema implementa o esquema clássico de **Phase Scrambling** descrito por:

> Refregier, P., & Javidi, B. (1995). *Optical image encryption based on input plane and Fourier plane random encoding*. Optics Letters, 20(7), 767–769.

A ideia é: a magnitude do espectro `|F(u,v)|` carrega a "energia" do sinal, enquanto a fase `φ(u,v)` carrega a "estrutura". Embaralhar a fase destrói visualmente a imagem, mas é completamente reversível se você conhece o offset aplicado.

A **simetria hermitiana 2D** `Phase(u,v) = -Phase(M-u, N-v)` é matematicamente necessária para que a IDFT produza um sinal estritamente real (sem parte imaginária residual).

---

## 👥 Autores

- Gabriel — Engenharia matemática e arquitetura
- Diego — Codesenvolvimento

Centro Universitário Senac · 2026

---

## 📄 Licença

Projeto acadêmico. Uso educacional permitido.
