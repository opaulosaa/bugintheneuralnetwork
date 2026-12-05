# Bug In The Neural Network

*Um escape room sobre saúde mental e computação.*

Jogo 3D feito em Unity para a disciplina de Computação Gráfica e Realidade Virtual (CGRV) da Universidade de Fortaleza (Unifor), 2026.

Cris estuda Ciência da Computação e tem uma apresentação importante amanhã às 9h. A tarde está passando e nada sai do lugar. O jogador explora o quarto de Cris e resolve três puzzles, cada um baseado em um conceito de Computação:

| Puzzle | Objeto | Conceito |
|---|---|---|
| 1 | Escrivaninha com post-its | Fila de prioridade |
| 2 | Mural de cortiça | Laço infinito e condição de parada |
| 3 | Celular na cama | Firewall e regras de filtragem |
| Final | Cortina | Abrir a cortina e pedir ajuda |

A cada puzzle resolvido, uma parte do quarto se arruma sozinha. Se o jogador ficar parado muito tempo, ouve um coração que acelera aos poucos.

## Equipe

- **Paulo Alencar:** programação e arquitetura.
- **Maria Clara Andrade:** narrativa, textos/interações e GDD.
- **Enzo Lima Cruz:** arte e ambientação 3D.
- **Natan Shinmon:** personagem, interface e testes.

## Como abrir

1. Instale o **Unity 6000.6.2f1** (Unity 6), com o Universal Render Pipeline.
2. No Unity Hub, clique em **Add project from disk** e escolha esta pasta.
3. Abra a cena `Assets/Scenes/SampleScene.unity` e aperte Play.

**Controles:** WASD ou setas para andar, **E** para interagir, mouse nos puzzles e **Esc** para fechar um painel.

## Novidades de dezembro

Montadas sozinhas ao dar Play (scripts em `Assets/Scripts/Extras`, sem precisar mexer na cena):

- **Gênero:** no menu inicial, o cartão *Personagem* escolhe entre boneco azul (menino) e rosa (menina). A última escolha vem pré-selecionada.
- **Coração na base de Cris:** o halo do chão virou um coração. Andando, ele fica rosado e calmo; parado, cresce, fica vermelho, pulsa com o batimento, solta ondas e acende uma luz vermelha.
- **Rolagem nos puzzles:** roda do mouse, barra à direita, setas e PageUp/PageDown. Em telas baixas a caixa encolhe e o resto rola; a resposta (acerto/erro) desce sozinha até aparecer.
- **Remédio na escrivaninha:** quando a ansiedade sobe (ou depois de 90 s), chega um lembrete do celular e o frasco pisca. Tomar acalma e devolve Vontade (uma vez só). Depois, o frasco vira um atalho para respirar junto.
- **Bit, o gato:** escondido embaixo de uma pilha de roupas (só o rabo aparece). Aperte E para tirar as roupas; depois ele segue Cris, vem para perto quando ela trava e ganha carinho com E.

- **Puzzle 4 agora é "dividir e conquistar"** (no lugar do deadlock): a apresentação de 2h é dividida em partes menores, recursivamente, até tudo caber em 30 min (caso base); depois a recursão mostra o primeiro passo.
- **Música no menu:** trilha lo-fi gerada por código, em loop, que some ao clicar em Jogar (tecla M silencia). Os botões do menu fazem um "blip".
- **Cama corrigida:** a cabeceira estava virada para o meio do quarto. O jogo corrige sozinho ao dar Play; para salvar na cena, use *Versão Cris → 10. Corrigir cama* e Ctrl+S.

Para escolher onde ficam o remédio e o gato, crie objetos vazios chamados `Ancora_Remedio` e `Ancora_Pet` na cena. Cada parte pode ser desligada em `ExtrasBootstrap.cs`.

## Ferramentas de editor

A cena é montada e ajustada pelos menus em **Bug In The Neural Network** (scripts em `Assets/Editor`). O menu **Versão Cris → Aplicar Tudo** aplica a versão atual: personagem, fim de tarde, textos, arrumação do quarto, batimentos e UI pixelada.

Os sprites da interface pixel são gerados por `Tools/gerar_ui_pixel.py`, que precisa do Pillow.

## Créditos de terceiros

- Móveis: [Furniture Kit da Kenney](https://kenney.nl) (CC0).
- Fontes: Jersey 15 (texto) e Silkscreen Bold (títulos), ambas sob a SIL Open Font License (`Assets/UI/Pixel/Fontes/OFL.txt`), com escala ajustada para o jogo. As antigas (VT323 e Press Start 2P) estão em `Tools/FontesAntigas`.
