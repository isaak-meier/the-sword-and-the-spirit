// The moves this version of the game came with, so "Reset" always has something to go back to. The game itself plays Assets/StreamingAssets/moves.txt.
namespace SwordAndSpirit.Core
{
static class StandardMoves
{
    public const string Heading = @"# The swordsman's moves. Each line is one key pose; the game glides from one to the next.
# Easiest way to edit: press K while playing to open the animation workshop. It writes this file.
# You can also edit by hand and save while the game runs: changes show within a quarter of a second.
#
# at     when. For cuts: 0 = button, 1 = the blade turns dangerous, 2 = it stops, 3 = back to rest. The real seconds are in feel.txt.
#        For the bow: 0 = string at rest, 1 = full draw, 2 = the follow-through is over (bow_follow in feel.txt).
#        For walk and run: 0 = right foot lands, 0.5 = left foot lands.
# side, up, ahead        sword hand, in metres. side: + is his right. up: from the ground
# turn, pitch, roll      where the blade points, in degrees. turn: 0 ahead, 90 right, 180 behind. pitch: 90 straight up. roll: spins the edge
#                        With the bow in hand: where its upper tip points. In bow aim: added to the aim, as swing right, tip forward, lean right
# lean, twist, hips      body, in degrees: bend forward, turn the chest right, turn the hips right
# drop                   how far he sinks at the knees, in metres
# grip                   left hand: 1 = on the sword, 0 = free, at lside, lup, lahead
# elbowR, elbowL         swings an elbow out (+) or in (-), in degrees
# wide, long             feet further apart than his footwork puts them, in metres: side to side, and front to back (left foot ahead)
# fside, fahead          both feet moved under him, in metres: + is his right, + is forward
# toes, knees            both turned out (+) or in (-), in degrees
# bend, sback            the bow: limbs bent further (1 = as at full draw), and string further back, in metres
# onstr, arrow           1 = his free hand holds the string; 1 = an arrow lies on it. Shooting does both by itself
# slide                  the bow moved up through his hand, or his right hand further up the spear, in metres
# apart                  the spear: his hands further apart on the shaft, in metres
";
    public const string Text = @"
[idle]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0     0.1    1.03    0.42      -8      40       0       4      14      10    0.06       1    -0.3       1     0.2       0       0

[walk] loop
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0    0.13    1.01    0.38      -6      34       0       6      10       4    0.07       1    -0.3       1     0.2       0       0
   0.5    0.09    1.04    0.42     -10      38       0       6      10       4    0.07       1    -0.3       1     0.2       0       0

[run] loop
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0     0.4    0.93    -0.3     168       2       0      15      12       4     0.1       0   -0.13    1.19    0.33       0       6
  0.25    0.41    0.89    -0.2     162      -5       0      16      10       4    0.11       0   -0.27    1.04     0.2       0       4
   0.5    0.39    0.91    -0.1     156      -9       0      15       6       4     0.1       0    -0.3    1.07   -0.25       0      -8
  0.75    0.41    0.89    -0.2     162      -5       0      16      10       4    0.11       0   -0.28    1.01    0.06       0       0

[dash]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0    0.42       1   -0.32     168       6       0      30      22      10    0.12       0   -0.12    1.12    0.36       0       0

[guard]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0   -0.24    1.19    0.46      68      30       0      -2     -14       4    0.11       1   -0.34     1.1     0.3       0       0

[charge]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0    0.42    0.84   -0.24     165       6       0      26      26      12    0.19       0    -0.2    0.92    0.36       0       0

[soar]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0    0.36    0.82   -0.24     172     -46       0      -7       8       0    0.05       0   -0.44    0.98   -0.14       0       0

[dive]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0     0.4    1.34    -0.1     150      42       0      18      18       8    0.06       0   -0.34    1.24     0.3       0       0

[cut 1]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0     0.1    1.03    0.42      -8      40       0       4      14      10    0.06       1    -0.3       1     0.2       0       0
     1    0.24    1.45    0.04     148      52       0      -3      44      24    0.09       1    -0.3       1     0.2       0       0
   1.5     0.1    1.27    0.46      42      22       0       8       2     -12    0.14       1    -0.3       1     0.2       0       0
  1.75   -0.05    1.12    0.49     -24      -6       0      12     -20     -20    0.17       1    -0.3       1     0.2       0       0
     2    -0.2    0.99    0.38     -84     -25       0      15     -37     -25    0.19       1    -0.3       1     0.2       0       0
   2.3   -0.27    0.93    0.22    -126     -24       0      16     -48     -27    0.19       1    -0.3       1     0.2       0       0
  2.55   -0.25    0.94    0.25    -118     -18       0      13     -42     -23    0.17       1    -0.3       1     0.2       0       0
     3     0.1    1.03    0.42      -8      40       0       4      14      10    0.06       1    -0.3       1     0.2       0       0

[cut 2]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0     0.1    1.03    0.42      -8      40       0       4      14      10    0.06       1    -0.3       1     0.2       0       0
     1   -0.27    0.97    0.18    -140     -16       0      13     -50     -30    0.19       1    -0.3       1     0.2       0       0
   1.5   -0.02    1.08    0.49     -36       0       0       8      -8      10    0.17       1    -0.3       1     0.2       0       0
  1.75    0.15    1.19    0.46      30      14       0       5      16      20    0.15       1    -0.3       1     0.2       0       0
     2     0.3    1.31    0.28      84      30       0       1      36      26    0.13       1    -0.3       1     0.2       0       0
   2.3    0.34    1.39     0.1     124      41       0      -2      47      29    0.12       1    -0.3       1     0.2       0       0
  2.55    0.32    1.37    0.14     116      38       0       0      42      26    0.12       1    -0.3       1     0.2       0       0
     3     0.1    1.03    0.42      -8      40       0       4      14      10    0.06       1    -0.3       1     0.2       0       0

[cut 3]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0     0.1    1.03    0.42      -8      40       0       4      14      10    0.06       1    -0.3       1     0.2       0       0
     1    0.09    1.64    0.03       8     142       0     -14      22      16    0.02       1    -0.3       1     0.2       0       0
  1.45    0.07     1.6    0.34       5      88       0       3      10       2    0.08       1    -0.3       1     0.2       0       0
   1.7    0.02     1.3    0.56       2      24       0      18      -3      -8    0.16       1    -0.3       1     0.2       0       0
     2   -0.04    0.92    0.52      -4     -24       0      31     -14     -15    0.24       1    -0.3       1     0.2       0       0
  2.25   -0.06    0.82    0.46      -8     -36       0      34     -18     -17    0.27       1    -0.3       1     0.2       0       0
   2.6   -0.05    0.85    0.47      -8     -31       0      30     -16     -15    0.24       1    -0.3       1     0.2       0       0
     3     0.1    1.03    0.42      -8      40       0       4      14      10    0.06       1    -0.3       1     0.2       0       0

[overhead]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0     0.1    1.03    0.42      -8      40       0       4      14      10    0.06       1    -0.3       1     0.2       0       0
  0.45    0.11    1.34    0.36       0      82       0      -2      14      10    0.06       1    -0.3       1     0.2       0       0
     1    0.06     1.7    0.02       4     152       0     -17      14       8       0       1    -0.3       1     0.2       0       0
  1.45    0.05    1.66    0.34       3      94       0       2       6       0    0.07       1    -0.3       1     0.2       0       0
   1.7    0.02    1.34    0.58       1      26       0      20      -2      -6    0.17       1    -0.3       1     0.2       0       0
     2       0    0.88    0.54       0     -28       0      35      -8     -10    0.27       1    -0.3       1     0.2       0       0
  2.25       0    0.78    0.47       0     -40       0      38     -10     -12     0.3       1    -0.3       1     0.2       0       0
   2.6       0     0.8    0.48       0     -36       0      34      -9     -11    0.27       1    -0.3       1     0.2       0       0
     3     0.1    1.03    0.42      -8      40       0       4      14      10    0.06       1    -0.3       1     0.2       0       0

[thrust]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0     0.1    1.03    0.42      -8      40       0       4      14      10    0.06       1    -0.3       1     0.2       0       0
   0.4    0.22     1.1    0.16      -6      14       0       3      34      18     0.1       0    -0.1     1.1    0.34       0       0
     1    0.32     1.2   -0.12      -5       0       0       1      52      28    0.13       0   -0.04    1.26    0.42       0       0
     2    0.05    1.29    0.66       0       0       0      22     -44     -26    0.22       0   -0.48     1.1   -0.24       0       0
  2.35    0.05    1.28    0.66       0      -1       0      22     -44     -26    0.22       0   -0.48    1.12   -0.24       0       0
     3     0.1    1.03    0.42      -8      40       0       4      14      10    0.06       1    -0.3       1     0.2       0       0

[bow]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0    0.35    0.88    0.06       0      41     -22       3      -8      -4    0.05       0   -0.34    0.92    0.24       0       0

[bow aim]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0    0.07     1.4    0.56       0       0       0       2      36      26    0.07       0    0.02    1.42     0.8       0       0
     1    0.11    1.47    0.02       0       0       0       0      62      36    0.09       0    0.02    1.45    0.88      10       0
   1.2    0.28    1.44   -0.22       6      14       4      -2      69      38    0.08       0       0    1.43    0.88      10       0
     2    0.32     1.3    -0.2      14      36      10       1      58      33    0.07       0   -0.06    1.24    0.82       8       0

[bow walk] loop
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0    0.33     0.9   -0.06      -4      36     -28       5      -2       0    0.06       0   -0.35    0.93    0.26       0       0
   0.5    0.29    0.95     0.2      -8      30     -32       5     -10      -4    0.06       0   -0.37    0.91    0.12       0       0

[bow run] loop
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0    0.31    1.02   -0.24      -6      26     -40      15       8       3     0.1       0   -0.32    1.02     0.3       6       0
  0.25    0.33       1    0.06     -10      20     -46      16       2       1    0.11       0   -0.38    0.98    0.16       4       6
   0.5    0.15    1.18    0.36     -14      14     -50      15      -6      -2     0.1       0    -0.4    0.97    0.02      -6       8
  0.75    0.33       1    0.06     -10      20     -46      16       2       1    0.11       0   -0.38    0.98    0.16       4       6

[bow dash]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0    0.38       1   -0.36     -16      10     -58      30      18       8    0.12       0   -0.22    1.08     0.4       0       0

[bow charge]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0    0.24    0.78    0.34     -34      24     -50      27     -20     -10    0.19       0   -0.46     0.9   -0.06       0      14

[bow soar]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0    0.24    1.86    0.16       8      66     -20      -7     -10      -4    0.05       0    -0.4    0.88   -0.08      10       0

[bow dive]
#   at    side      up   ahead    turn   pitch    roll    lean   twist    hips    drop    grip   lside     lup  lahead  elbowR  elbowL
     0    0.46    1.32   -0.08     -30      58     -36      17      -8      -4    0.06       0   -0.46    1.26     0.2      10      10

[spear]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.27   0.93  -0.02    -13     13      0      5     38     26   0.09      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0

[spear walk] loop
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.27   0.92  -0.05    -13     11      0      5     32     16   0.09      1  -0.34   0.95   0.18      0      0      0      0      0      0      0      0      0      0      0      0      0      0
   0.5   0.27   0.95   0.02    -13     14      0      5     28     14   0.09      1  -0.34   0.95   0.18      0      0      0      0      0      0      0      0      0      0      0      0      0      0

[spear run] loop
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.37    0.9  -0.22    170     10      0     15     10      4    0.1      0  -0.14   1.18   0.33      0      6      0      0      0      0      0      0      0      0      0      0   0.42      0
  0.25   0.38   0.88   -0.1    170      7      0     15      7      3    0.1      0  -0.28   1.04   0.18      0      0      0      0      0      0      0      0      0      0      0      0   0.42      0
   0.5   0.37    0.9   0.02    170      5      0     15      3      3    0.1      0  -0.31   1.06  -0.24      0     -8      0      0      0      0      0      0      0      0      0      0   0.42      0
  0.75   0.38   0.88   -0.1    170      7      0     15      7      3    0.1      0  -0.29   1.01   0.05      0      0      0      0      0      0      0      0      0      0      0      0   0.42      0

[spear dash]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.38   0.98  -0.28    172     12      0     31     24     10   0.13      0  -0.12    1.1   0.38      0      0      0      0      0      0      0      0      0      0      0      0   0.42      0

[spear spin]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.04   1.24   0.52     90      0      0      2    -14      6   0.13      0  -0.34   1.02    0.3      0      0   0.08      0      0      0      0      0      0      0      0      0  0.525      0

[spear charge]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.36    0.8   -0.2    168     10      0     27     26     12    0.2      0   -0.2   0.92   0.36      0      0      0      0      0      0      0      0      0      0      0      0   0.42      0

[spear soar]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.34   0.86  -0.18    174    -48      0     -7      8      0   0.05      0  -0.44   0.98  -0.14      0      0      0      0      0      0      0      0      0      0      0      0   0.42      0

[spear dive]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0    0.3   1.52   -0.1     -6    -38      0     16     34     14   0.06      1  -0.34   0.95   0.18      0      0      0      0      0      0      0      0      0      0      0      0      0  -0.08

[jab 1]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.27   0.93  -0.02    -13     13      0      5     38     26   0.09      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0
  0.55   0.33   1.02  -0.24     -9      5      0      5     46     30   0.11      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0
     1   0.34   1.06  -0.26     -9      3      0      5     48     31   0.12      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0
   1.5   0.13    1.2   0.36     -3      1      0     12      2     10   0.15      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0  -0.24
     2   0.11   1.22   0.42     -2      0      0     14     -4      6   0.16      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0  -0.28
   2.2   0.16   1.17   0.28     -5      2      0     11     10     12   0.14      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0  -0.18
     3   0.27   0.93  -0.02    -13     13      0      5     38     26   0.09      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0

[jab 2]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.27   0.93  -0.02    -13     13      0      5     38     26   0.09      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0
  0.55   0.31    1.2   -0.2    -10     -3      0      5     44     28   0.09      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0
     1   0.33   1.28  -0.24     -9     -4      0      2     48     30   0.09      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0
   1.5   0.12   1.36    0.4     -2     -2      0     13     -6      4   0.13      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0  -0.26
     2   0.09   1.36   0.46      0     -2      0     16    -14      0   0.15      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0   -0.3
   2.2   0.15   1.28    0.3     -4      0      0     12      6      8   0.13      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0  -0.18
     3   0.27   0.93  -0.02    -13     13      0      5     38     26   0.09      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0

[long jab]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.27   0.93  -0.02    -13     13      0      5     38     26   0.09      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0
   0.5   0.36   0.98   -0.3     -9      4      0      4     54     34   0.18      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0   0.02
     1   0.38      1  -0.36     -8      4      0      2     62     38   0.23      1  -0.34   0.95   0.18      0      0      0   0.26      0      0      0      0      0      0      0      0      0   0.04
  1.45   0.14   1.24   0.42     -1      2      0     20    -22    -12   0.24      1  -0.34   0.95   0.18      0      0      0    0.4      0      0      0      0      0      0      0      0  -0.16  -0.36
     2   0.05   1.31   0.66      0      1      0     25    -48    -28   0.27      0   -0.5   1.08   -0.3      0      0      0    0.4      0      0      0      0      0      0      0      0  -0.36      0
   2.4   0.05    1.3   0.65      0      0      0     25    -47    -28   0.27      0   -0.5   1.08   -0.3      0      0      0    0.4      0      0      0      0      0      0      0      0  -0.36      0
  2.72   0.18    1.1    0.3     -6      6      0     14      2      4   0.17    0.6  -0.34   0.95   0.18      0      0      0   0.24      0      0      0      0      0      0      0      0  -0.12   -0.2
     3   0.27   0.93  -0.02    -13     13      0      5     38     26   0.09      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0

[sweep]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.27   0.93  -0.02    -13     13      0      5     38     26   0.09      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0
  0.45   0.38   1.02   0.02     70      8      0      8     48     30   0.18      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0  -0.18  -0.08
     1    0.4   0.84  -0.12    125    -15      0     18     58     34   0.36      1  -0.34   0.95   0.18      0      0    0.1    0.1      0      0      0      0      0      0      0      0  -0.18  -0.14
   1.5    0.1   0.74   0.42      3    -16      0     27      4     -2   0.42      1  -0.34   0.95   0.18      0      0   0.14    0.1      0      0      0      0      0      0      0      0  -0.18   -0.1
     2  -0.22   0.76   0.26   -120    -14      0     24    -50    -30    0.4      1  -0.34   0.95   0.18      0      0   0.12    0.1      0      0      0      0      0      0      0      0  -0.18  -0.16
   2.3  -0.26    0.8   0.18   -140     -8      0     20    -56    -32   0.34      1  -0.34   0.95   0.18      0      0   0.08    0.1      0      0      0      0      0      0      0      0  -0.18  -0.18
  2.65   -0.1   0.98   0.34    -70     10      0     12    -20     -8    0.2      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0   -0.1
     3   0.27   0.93  -0.02    -13     13      0      5     38     26   0.09      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0

[throw]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.27   0.93  -0.02    -13     13      0      5     38     26   0.09      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0
   0.5    0.4    1.4   -0.1     -4     12      0      0     46     30    0.1      0  -0.16    1.3   0.45      0      0      0    0.1      0      0      0      0      0      0      0      0   0.25      0
     1   0.34   1.66  -0.34     -3      4      0     -8     64     38   0.12      0  -0.16   1.44    0.6      0      0      0   0.12      0      0      0      0      0      0      0      0   0.42      0
   1.4    0.2   1.66   0.42      0     -2      0     14     -6     -4   0.14      0  -0.36   1.16    0.2      0      0      0   0.12      0      0      0      0      0      0      0      0   0.42      0
  1.75   0.02   1.28   0.62     -4    -26      0     28    -44    -24    0.2      0  -0.46   1.02  -0.22      0      0      0   0.12      0      0      0      0      0      0      0      0   0.42      0
   2.1  -0.16   0.94   0.44    -20    -44      0     30    -54    -28   0.22      0  -0.46      1  -0.26      0      0      0   0.12      0      0      0      0      0      0      0      0   0.42      0
     3   0.27   0.93  -0.02    -13     13      0      5     38     26   0.09      1  -0.34   0.95   0.18      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0

[finish right]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
   0.5   0.38    1.3    0.2     46     46      0      0     38     24   0.09    0.6   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
     1    0.5   1.52  -0.02     88     34      0     -6     60     36   0.12    0.2   -0.2   1.26   0.42      0      0      0   0.14      0      0      0      0      0      0      0      0      0      0
   1.5    0.2    1.3   0.56     10     10      0     12      4      0   0.19    0.4   -0.3   1.16    0.3      0      0      0   0.18      0      0      0      0      0      0      0      0      0      0
     2  -0.34    1.1    0.3   -108     -4      0     17    -50    -26   0.22      0  -0.52   1.08  -0.12      0      0      0    0.2      0      0      0      0      0      0      0      0      0      0
   2.3   -0.4   1.08   0.18   -132     -2      0     15    -56    -28   0.21      0  -0.52   1.06  -0.16      0      0      0   0.18      0      0      0      0      0      0      0      0      0      0
  2.65   -0.2   1.06   0.36    -70     22      0      9    -18     -8   0.13    0.5   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
     3    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0

[finish left]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
   0.5  -0.16   1.18   0.34    -62     28      0      2    -24    -10    0.1      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
     1  -0.34   1.32   0.12   -104     14      0     -2    -58    -28   0.14    0.8   -0.3    1.2    0.1      0      0      0   -0.1      0      0      0      0      0      0      0      0      0      0
   1.5    0.1   1.26   0.58     -4      6      0     12      0      4   0.19    0.4  -0.34    1.1    0.3      0      0      0  -0.14      0      0      0      0      0      0      0      0      0      0
     2   0.54   1.16   0.24    100      0      0     16     48     28   0.22      0  -0.44   1.12   0.16      0      0      0  -0.16      0      0      0      0      0      0      0      0      0      0
   2.3   0.58   1.14    0.1    122      2      0     14     54     30   0.21      0  -0.42    1.1   0.22      0      0      0  -0.14      0      0      0      0      0      0      0      0      0      0
  2.65   0.36   1.08   0.34     52     24      0      8     30     18   0.13    0.5   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
     3    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0

[finish low]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
   0.5  -0.06   0.92    0.3    -44     -8      0     14    -22    -10    0.2      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
     1  -0.17   0.74    0.3    -50    -16      0     24    -44    -22   0.34    0.9   -0.3      1    0.2      0      0   0.12  -0.08      0      0      0      0      0      0      0      0      0      0
   1.5  -0.02   0.84   0.56    -14      2      0     22     -4      0    0.3      1   -0.3      1    0.2      0      0   0.12  -0.14      0      0      0      0      0      0      0      0      0      0
     2   0.16    1.5   0.42     20     72      0     -2     26     14    0.1      1   -0.3      1    0.2      0      0   0.06  -0.12      0      0      0      0      0      0      0      0      0      0
   2.3   0.18    1.6   0.28     26     92      0     -8     30     16   0.06      1   -0.3      1    0.2      0      0      0   -0.1      0      0      0      0      0      0      0      0      0      0
  2.65   0.12   1.28    0.4      4     62      0      0     18     10   0.07      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
     3    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0

[dodge up]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
   0.3   0.36    1.3    0.2     60     30      0     16     10      4      0      0  -0.46   1.42   0.24      0      0      0      0      0      0      0      0      0      0      0      0      0      0
   0.7    0.4   1.22   0.14     66     14      0     12      6      2   0.02      0  -0.48    1.3   0.18      0      0      0      0      0      0      0      0      0      0      0      0      0      0
     1    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0

[dodge down]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
   0.3   0.42   0.84    0.1     74      4      0    -36     16      6    0.4      0  -0.46   0.98   0.34      0      0   0.16   0.24      0      0      0     18      0      0      0      0      0      0
  0.65   0.42    0.8    0.1     74      2      0    -30     16      6   0.42      0  -0.46   0.92    0.3      0      0   0.16   0.24      0      0      0     18      0      0      0      0      0      0
     1    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0

[dodge left]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
   0.3   0.38   1.02   0.18     58     10      0     14     44     26   0.22      0   -0.5   1.06   0.16      0      0   0.24      0      0      0      0      0      0      0      0      0      0      0
   0.7   0.36   0.98   0.22     50     14      0     14     40     24   0.24      0  -0.46   1.02    0.2      0      0   0.22      0      0      0      0      0      0      0      0      0      0      0
     1    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0

[dodge right]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
   0.3   0.18   1.06   0.34     14     30      0     14    -36    -22   0.22      0  -0.44    1.2   0.36      0      0   0.24      0      0      0      0      0      0      0      0      0      0      0
   0.7   0.18   1.02   0.34     14     30      0     14    -32    -20   0.24      0  -0.42   1.14   0.34      0      0   0.22      0      0      0      0      0      0      0      0      0      0      0
     1    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0

[parry]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
  0.22   -0.1   1.44   0.52    -44     34      0      6    -26    -12   0.08      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
  0.55    0.4   1.52   0.34     62     40      0     -4     34     18   0.05      0   -0.4    1.1   0.26      0      0      0      0      0      0      0      0      0      0      0      0      0      0
     1    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0

[winded]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.24    0.8    0.3     26    -36      0     30     12      6   0.17      0   -0.2   0.74   0.24      0      0   0.12      0      0      0      0     10      0      0      0      0      0      0

[heart stab]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
  0.45   0.15   1.34   0.34     34      6      0      2     16      8    0.1      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
   0.8   0.16    1.7   0.26     62    -42      0     -8     22     10   0.04      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
     1   0.14   1.76   0.28     64    -50      0    -10     22     10   0.04      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
   1.5   0.06   1.58   0.44     24    -76      0     12      6      2   0.16      1   -0.3      1    0.2      0      0    0.1      0      0      0      0      0      0      0      0      0      0      0
     2   0.02    1.2   0.46      4    -86      0     30      0      0   0.34      1   -0.3      1    0.2      0      0   0.16      0      0      0      0     12      0      0      0      0      0      0
   2.5   0.02   1.18   0.46      4    -86      0     33      0      0   0.36      1   -0.3      1    0.2      0      0   0.16      0      0      0      0     12      0      0      0      0      0      0
  2.72   0.06   1.46    0.4     14    -78      0     14      6      4   0.16      1   -0.3      1    0.2      0      0    0.1      0      0      0      0      0      0      0      0      0      0      0
  2.88   0.26   1.12   0.34     30    -24      0      6     18     10   0.08    0.4   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
     3    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0

[neck slice]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0    0.1    1.1   0.42    -30     26      0      8      0      0    0.1      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
  0.12  -0.26   1.02   0.22   -128      2      0     18    -44    -24   0.22      1   -0.3      1    0.2      0      0      0  -0.22      0      0      0      0      0      0      0      0      0      0
  0.24   -0.3   1.02   0.16   -146      0      0     22    -54    -30   0.27      1   -0.3      1    0.2      0      0      0  -0.26      0      0      0      0      0      0      0      0      0      0
 0.265  -0.02   1.28    0.5    -40      4      0     18    -12     -4   0.24    0.4  -0.36   1.06    0.2      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0
  0.29   0.46   1.42   0.34     72      5      0     20     30     18   0.25      0   -0.5   1.06   0.06      0      0      0   0.34      0      0      0      0      0      0      0      0      0      0
  0.33    0.6   1.36      0    118      6      0     26     46     28    0.3      0  -0.52   1.02  -0.02      0      0      0   0.46      0      0      0      0      0      0      0      0      0      0
  0.42   0.61   1.34  -0.04    124      5      0     27     48     28   0.31      0  -0.52      1  -0.04      0      0      0   0.46      0      0      0      0      0      0      0      0      0      0
   0.7   0.58   1.28   0.02    116      2      0     22     42     24   0.26      0   -0.5   0.98      0      0      0      0    0.4      0      0      0      0      0      0      0      0      0      0
  0.77   0.46   1.24   0.26     60     38      0     10     24     14   0.14      0  -0.44   0.98    0.1      0      0      0    0.2      0      0      0      0      0      0      0      0      0      0
  0.82   0.54   0.92   0.18     82    -40      0      8     34     18   0.12      0  -0.44   0.96    0.1      0      0      0   0.16      0      0      0      0      0      0      0      0      0      0
   0.9   0.52   0.92   0.18     80    -38      0      6     30     16    0.1      0  -0.44   0.96    0.1      0      0      0    0.1      0      0      0      0      0      0      0      0      0      0
     1    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0

[slain]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0   0.44   1.02   0.16     58    -10      0    -16    -14     -6   0.04      0  -0.48   1.12   0.18      0      0      0      0      0      0      0      0      0      0      0      0      0      0
  0.26   0.44   0.96   0.12     66    -22      0     -8     -6     -2   0.03      0  -0.46   1.02   0.16      0      0      0      0      0      0      0      0      0      0      0      0      0      0
  0.31   0.45   0.92    0.1     74    -28      0    -13     12      4   0.02      0  -0.44   1.06   0.18      0      0      0      0      0      0      0      0      0      0      0      0      0      0
  0.48   0.44   0.87   0.05     82    -34      0      0      4      2   0.03      0   -0.1   1.36    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
   0.6   0.44   0.84   0.06     84    -36      0      9      2      0    0.1      0  -0.08   1.38   0.19      0      0      0      0      0      0      0      0      0      0      0      0      0      0
  0.74   0.44    0.8   0.08     80    -34      0     20      0      0   0.42      0  -0.08   1.36   0.19      0      0    0.1      0      0      0      0      8      0      0      0      0      0      0
   0.9    0.5    1.1    0.1     60     -6      0      6      4      0   0.16      0   -0.3    1.3   0.12      0      0    0.1      0      0      0      0      0      0      0      0      0      0      0
     1   0.54    1.3   0.06     52      4      0      0      6      0   0.03      0   -0.4    1.4   0.08      0      0   0.14      0      0      0      0      0      0      0      0      0      0      0

[jump smash]
#   at   side     up  ahead   turn  pitch   roll   lean  twist   hips   drop   grip  lside    lup lahead elbowR elbowL   wide   long  fside fahead   toes  knees   bend  sback  onstr  arrow  slide  apart
     0    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
   0.5    0.1   1.46   0.36      2     92      0     -6     10      6   0.08      1   -0.3      1    0.2      0      0   0.06    0.1      0      0      0      0      0      0      0      0      0      0
     1   0.05   1.74  -0.04      3    158      0    -22      6      4    0.1      1   -0.3      1    0.2      0      0   0.06    0.1      0      0      0      0      0      0      0      0      0      0
   1.4   0.04   1.68   0.32      2     96      0      4      2      0   0.12      1   -0.3      1    0.2      0      0   0.06    0.1      0      0      0      0      0      0      0      0      0      0
   1.7   0.02    1.2    0.6      1     14      0     30     -2     -4    0.2      1   -0.3      1    0.2      0      0   0.06    0.1      0      0      0      0      0      0      0      0      0      0
     2      0   0.72    0.6      0    -24      0     42     -4     -6   0.27      1   -0.3      1    0.2      0      0   0.06    0.1      0      0      0      0      0      0      0      0      0      0
   2.7      0   0.70   0.58      0    -25      0     42     -4     -6   0.28      1   -0.3      1    0.2      0      0   0.06    0.1      0      0      0      0      0      0      0      0      0      0
  2.86   0.04   0.86    0.5     -2      6      0     24      4      2   0.18      1   -0.3      1    0.2      0      0   0.06    0.1      0      0      0      0      0      0      0      0      0      0
     3    0.1   1.03   0.42     -8     40      0      4     14     10   0.06      1   -0.3      1    0.2      0      0      0      0      0      0      0      0      0      0      0      0      0      0
";
}
}
