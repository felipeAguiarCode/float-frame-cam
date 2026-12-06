# ADR 0001 — WPF e Windows MediaCapture

## Decisão

Usar WPF para a janela transparente com renderização via `WriteableBitmap` e Windows MediaCapture/MediaFrameReader para receber vídeo em modo compartilhado. O processo inicia a captura em STA e separa os efeitos estáticos do bitmap. O Core contém política de captura, configuração e cálculo de layout. O App possui as janelas e o interop do Windows.

## Consequências

A disponibilidade da fonte e o formato negociado dependem do Windows e dos drivers. A ponte copia dados BGRA da memória do frame com o stride real, consulta `IMemoryBufferByteAccess` via COM e fecha cada objeto nativo. Um slot com substituição mantém a latência e a memória limitadas. O modo compartilhado preserva a configuração do dispositivo. A composição de janelas em camadas e a captura por terceiros exigem teste no ambiente alvo.

## Evidência inicial

O spike no Windows 11 com webcam integrada pintou 140 frames de 1920×1080 em uma janela transparente com clip circular, com primeiro frame em 1,275 s e encerramento do reader bem-sucedido. A prova mantém a abordagem planejada. [Contrato de IMemoryBufferReference](https://learn.microsoft.com/en-us/uwp/api/windows.foundation.imemorybufferreference) · [MediaFrameReader](https://learn.microsoft.com/en-us/windows/apps/develop/camera/process-media-frames-with-mediaframereader)
