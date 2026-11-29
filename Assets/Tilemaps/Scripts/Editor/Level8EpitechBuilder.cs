using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Tilemaps;

public static class Level8EpitechBuilder
{
    const string TilesDir = "Assets/Tilemaps/Tiles";
    const string SpritesDir = "Assets/Tilemaps/Sprites/Level8";
    const string Prefix = "L8_";

    struct GroupDef
    {
        public string name, cells; public ActivablePlatforms.CollisionMode mode;
        public ActivablePlatforms.State start, inactive; public bool stay;
        public GroupDef(string n, ActivablePlatforms.CollisionMode m, ActivablePlatforms.State s, ActivablePlatforms.State i, bool st, string c)
        { name = n; mode = m; start = s; inactive = i; stay = st; cells = c; }
    }

    struct ButtonDef
    {
        public int x, y; public TileButton.Mode mode; public TileButton.Activateur act; public bool objets; public string note;
        public string[] cibles, press, release;
        public ButtonDef(int x, int y, TileButton.Mode m, TileButton.Activateur a, bool o, string note, string[] c, string[] p, string[] r)
        { this.x = x; this.y = y; mode = m; act = a; objets = o; this.note = note; cibles = c; press = p; release = r; }
    }

    struct MoverDef
    {
        public string name; public int x0, x1, y, dx, dy; public float speed, pause;
        public MoverDef(string n, int x0, int x1, int y, int dx, int dy, float s, float p)
        { name = n; this.x0 = x0; this.x1 = x1; this.y = y; this.dx = dx; this.dy = dy; speed = s; pause = p; }
    }

    struct WindDef
    {
        public string name; public int x0, x1, y0, y1; public Vector2 dir; public float speed;
        public WindDef(string n, int x0, int x1, int y0, int y1, Vector2 d, float s)
        { name = n; this.x0 = x0; this.x1 = x1; this.y0 = y0; this.y1 = y1; dir = d; speed = s; }
    }

    struct RiseDef
    {
        public int x0, x1, y0, y1; public float target, speed;
        public RiseDef(int x0, int x1, int y0, int y1, float t, float s)
        { this.x0 = x0; this.x1 = x1; this.y0 = y0; this.y1 = y1; target = t; speed = s; }
    }

    static readonly Vector3 SpawnPosition = new Vector3(2f, 11.4f, 0f);

    const string SolData = "-93:-57,34,S 473,35,S|-92:-60,37,S 473,37,S|-91:-61,38,S 473,38,S|-90:-63,40,S 473,40,S|-89:-64,41,S 473,41,S|-88:-64,41,S 473,42,S|-87:-65,42,S 473,42,S|-86:-66,16,S -50,1,G -30,7,S 473,7,S 500,1,R 501,15,S|-85:-66,13,S -53,1,G -30,7,S 473,7,S 502,1,R 503,13,S|-84:-66,12,S -30,7,S 473,7,S 504,12,S|-83:-66,10,S -56,1,G -30,7,S 473,7,S 505,1,R 506,10,S|-82:-67,10,S -31,8,S 473,8,S 507,9,S|-81:-67,10,S -38,15,S 473,15,S 508,8,S|-80:-67,9,S -42,19,S 473,19,S 508,8,S|-79:-67,8,S -44,21,S 473,21,S 509,7,S|-78:-67,8,S -44,21,S 473,21,S 509,7,S|-77:-67,8,S -45,22,S 473,22,S 509,7,S|-76:-67,8,S -45,22,S 473,22,S 509,7,S|-75:-67,7,S -45,21,S 474,21,S 509,7,S|-74:-67,8,S -45,14,S 481,14,S 509,7,S|-73:-67,8,S -45,10,S 485,10,S 509,7,S|-72:-67,8,S -45,8,S 487,8,S 509,7,S|-71:-67,8,S -45,8,S 487,8,S 509,7,S|-70:-67,8,S -45,7,S 488,7,S 509,7,S|-69:-67,8,S -45,7,S 488,7,S 509,7,S|-68:-67,8,S -45,7,S 488,7,S 509,7,S|-67:-66,7,S -45,7,S 488,7,S 509,7,S|-66:-66,7,S -45,7,S 488,7,S 509,7,S|-65:-66,7,S -45,7,S 488,7,S 509,7,S|-64:-66,7,S -45,7,S 488,7,S 509,7,S|-63:-66,7,S -45,7,S -22,491,S 488,7,S 509,7,S|-62:-66,7,S -45,7,S -22,491,S 488,7,S 509,7,S|-61:-66,7,S -45,7,S -22,491,S 488,7,S 509,7,S|-60:-66,7,S -45,7,S -22,491,S 488,7,S 509,7,S|-59:-66,7,S -45,7,S -22,491,S 488,7,S 509,7,S|-58:-66,7,S -45,7,S -22,34,S 45,97,S 152,21,S 176,86,S 288,67,S 358,6,S 367,29,S 406,44,S 459,10,S 488,7,S 509,7,S|-57:-66,7,S -45,7,S -22,34,S 45,97,S 152,21,S 176,86,S 288,67,S 358,6,S 367,29,S 406,44,S 459,10,S 488,7,S 509,7,S|-56:-66,7,S -45,7,S -22,27,S 5,1,G 80,1,R 81,62,S 158,1,R 159,1,S 160,1,G 206,1,R 207,48,S 255,1,G 288,57,S 345,1,G 380,1,R 381,13,S 394,1,G 411,34,S 445,1,G 462,7,S 488,7,S 509,7,S|-55:-66,7,S -45,7,S -22,23,S 1,1,G 82,60,S 208,44,S 252,1,G 293,1,R 294,46,S 340,1,G 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|-54:-66,7,S -45,7,S -22,21,S -1,1,G 82,60,S 208,43,S 298,40,S 338,1,G 383,10,S 411,33,S 462,7,S 488,7,S 509,7,S|-53:-66,7,S -45,7,S -22,18,S -4,1,G 82,60,S 208,39,S 247,1,G 298,36,S 334,1,G 383,10,S 411,33,S 462,7,S 488,7,S 509,7,S|-52:-66,7,S -45,7,S -22,17,S 54,10,S 82,60,S 208,38,S 330,1,R 331,1,S 332,1,G 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|-51:-66,7,S -45,7,S -22,16,S 54,10,S 82,60,S 160,30,S 208,37,S 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|-50:-66,7,S -45,7,S -22,14,S -8,1,G 54,10,S 82,60,S 160,30,S 208,36,S 382,11,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-49:-66,7,S -45,7,S -22,13,S 54,10,S 82,60,S 160,30,S 208,35,S 382,11,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-48:-66,7,S -45,7,S -22,12,S 54,10,S 82,60,S 160,30,S 208,34,S 305,22,S 382,11,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-47:-66,7,S -45,7,S -22,11,S 54,10,S 82,60,S 160,30,S 208,33,S 305,20,S 382,11,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-46:-66,7,S -45,7,S -22,11,S 54,10,S 82,60,S 160,30,S 208,32,S 305,19,S 382,11,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-45:-66,7,S -45,7,S -22,10,S 54,10,S 82,60,S 160,30,S 208,32,S 305,19,S 382,1" +
        "1,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-44:-66,7,S -45,7,S -22,10,S 54,10,S 82,60,S 160,30,S 208,31,S 305,18,S 382,11,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-43:-66,7,S -45,7,S -22,10,S 54,10,S 82,60,S 160,30,S 208,31,S 305,17,S 382,11,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-42:-66,7,S -45,7,S -22,9,S 54,10,S 82,60,S 160,30,S 208,30,S 305,17,S 383,10,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-41:-66,7,S -45,7,S -22,8,S 54,10,S 82,60,S 160,30,S 208,29,S 305,16,S 383,10,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-40:-66,7,S -45,7,S -22,8,S 54,10,S 82,60,S 160,30,S 208,29,S 305,16,S 382,11,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-39:-66,7,S -45,7,S -22,7,S 53,11,S 82,60,S 160,30,S 208,29,S 304,16,S 381,12,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-38:-66,7,S -45,7,S -22,7,S 7,57,S 82,60,S 160,30,S 208,29,S 258,61,S 346,47,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-37:-66,7,S -45,7,S -22,7,S 6,58,S 82,60,S 160,30,S 208,29,S 257,62,S 345,48,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-36:-66,7,S -45,7,S -22,7,S 5,59,S 82,60,S 160,30,S 208,28,S 256,62,S 343,50,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-35:-66,7,S -45,7,S -22,7,S 4,60,S 82,60,S 160,30,S 208,28,S 255,63,S 342,51,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-34:-66,7,S -45,7,S -22,7,S 3,61,S 82,60,S 160,30,S 208,28,S 255,63,S 341,52,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-33:-66,7,S -45,7,S -22,7,S 3,61,S 82,60,S 160,30,S 208,28,S 255,63,S 340,53,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-32:-66,7,S -45,7,S -22,7,S 3,61,S 82,60,S 160,30,S 208,28,S 254,64,S 339,54,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,7,S|-31:-67,8,S -45,7,S -22,7,S 3,61,S 82,60,S 160,30,S 208,28,S 254,63,S 339,54,S 404,2,S 411,33,S 450,2,S 462,7,S 488,7,S 509,8,S|-30:-67,8,S -45,7,S -22,7,S 3,61,S 82,60,S 160,30,S 208,28,S 254,63,S 338,55,S 404,2,S 411,33,S 450,2,S 462,33,S 509,8,S|-29:-67,8,S -45,7,S -22,7,S 3,61,S 82,60,S 160,30,S 208,28,S 254,63,S 338,55,S 404,2,S 411,33,S 450,2,S 462,33,S 509,8,S|-28:-67,8,S -45,7,S -22,7,S 3,61,S 83,59,S 160,30,S 208,28,S 255,61,S 337,56,S 404,2,S 411,33,S 450,2,S 462,33,S 509,8,S|-27:-68,9,S -45,7,S -22,7,S 4,60,S 83,59,S 160,30,S 208,28,S 255,61,S 337,56,S 404,2,S 411,33,S 450,2,S 462,33,S 509,9,S|-26:-69,10,S -45,7,S -22,7,S 5,59,S 84,58,S 160,30,S 208,28,S 256,60,S 336,57,S 404,2,S 411,33,S 450,2,S 462,33,S 509,10,S|-25:-70,11,S -45,7,S -22,8,S -10,24,S 43,21,S 84,11,S 108,34,S 160,30,S 208,41,S 253,9,S 291,24,S 336,71,S 411,7,S 435,10,S 449,71,S|-24:-73,13,S -45,7,S -22,8,S -10,24,S 43,22,S 85,10,S 108,34,S 160,30,S 208,41,S 253,9,S 291,24,S 336,71,S 411,7,S 435,10,S 449,73,S|-23:-74,14,S -46,8,S -22,7,S 52,1,R 53,12,S 98,2,S 103,2,S 111,1,R 112,4,S 121,21,S 160,30,S 208,29,S 303,1,R 304,11,S 336,57,S 510,14,S|-22:-74,14,S -46,8,S -22,8,S 54,11,S 114,1,R 115,27,S 160,30,S 208,29,S 305,10,S 336,57,S 510,14,S|-21:-74,14,S -47,9,S -22,9,S 54,12,S 1" +
        "17,1,R 118,24,S 160,30,S 208,30,S 305,10,S 336,57,S 510,14,S|-20:-74,13,S -48,10,S -22,9,S 54,12,S 120,1,R 121,21,S 160,30,S 208,30,S 305,10,S 336,57,S 497,1,S 511,13,S|-19:-74,12,S -48,10,S -22,10,S 54,12,S 123,19,S 160,30,S 208,31,S 305,10,S 336,57,S 462,36,S 512,12,S|-18:-74,11,S -49,11,S -22,10,S 54,12,S 123,19,S 160,30,S 208,32,S 305,10,S 336,57,S 462,37,S 513,11,S|-17:-74,8,S -66,1,G -52,14,S -22,11,S 54,13,S 124,1,R 125,17,S 160,30,S 208,33,S 305,10,S 336,57,S 462,39,S 514,1,R 515,9,S|-16:-74,7,S -53,14,S -22,12,S 54,14,S 126,16,S 160,30,S 208,34,S 305,10,S 336,57,S 462,41,S 517,7,S|-15:-74,7,S -54,15,S -22,13,S 54,14,S 127,15,S 160,30,S 208,34,S 305,10,S 336,57,S 462,41,S 517,7,S|-14:-74,8,S -53,14,S -22,13,S 54,15,S 128,14,S 160,30,S 208,35,S 305,10,S 336,57,S 462,42,S 516,8,S|-13:-74,8,S -53,14,S -22,13,S 54,16,S 129,13,S 160,30,S 208,35,S 305,10,S 336,57,S 462,41,S 516,8,S|-12:-74,9,S -52,1,R -51,13,S -22,12,S 54,17,S 129,13,S 160,30,S 208,34,S 305,10,S 336,57,S 462,7,S 488,14,S 514,10,S|-11:-74,11,S -50,1,R -49,11,S -22,11,S 54,18,S 129,13,S 160,30,S 208,32,S 305,10,S 336,57,S 462,7,S 488,11,S 499,1,G 513,11,S|-10:-74,13,S -48,10,S -22,10,S 54,19,S 130,12,S 160,30,S 208,32,S 305,10,S 336,57,S 462,7,S 488,10,S 512,12,S|-9:-74,13,S -48,10,S -22,10,S 54,21,S 131,11,S 160,30,S 208,31,S 305,10,S 336,57,S 462,7,S 488,10,S 511,13,S|-8:-74,14,S -47,9,S -22,9,S 54,24,S 131,11,S 160,30,S 208,30,S 305,10,S 336,57,S 462,7,S 488,9,S 510,14,S|-7:-73,13,S -46,8,S -22,9,S 54,26,S 132,10,S 160,30,S 208,30,S 305,10,S 336,57,S 462,7,S 488,8,S 510,13,S|-6:-73,13,S -46,8,S -22,8,S 53,29,S 132,10,S 160,30,S 208,29,S 304,11,S 336,57,S 462,7,S 488,7,S 510,13,S|-5:-72,12,S -45,7,S -22,8,S 7,103,S 132,10,S 160,30,S 208,29,S 259,56,S 336,57,S 412,31,S 462,7,S 488,7,S 510,11,S|-4:-70,11,S -45,7,S -22,8,S 6,105,S 132,10,S 160,30,S 208,29,S 257,59,S 336,57,S 411,33,S 462,7,S 488,7,S 509,11,S|-3:-68,9,S -45,7,S -22,7,S 5,108,S 132,10,S 160,30,S 208,29,S 256,60,S 336,57,S 411,33,S 462,7,S 488,7,S 509,10,S|-2:-68,9,S -45,7,S -22,7,S 4,110,S 132,10,S 160,30,S 208,29,S 255,61,S 337,56,S 411,33,S 462,7,S 488,7,S 509,9,S|-1:-67,8,S -45,7,S -22,7,S 3,111,S 132,10,S 160,30,S 208,28,S 255,62,S 337,56,S 411,33,S 462,7,S 488,7,S 509,8,S|0:-67,8,S -45,7,S -22,7,S 3,111,S 132,10,S 160,30,S 208,28,S 255,62,S 338,55,S 411,33,S 462,7,S 488,7,S 509,8,S|1:-67,8,S -45,7,S -22,7,S 3,112,S 132,10,S 160,30,S 208,28,S 254,63,S 338,55,S 411,33,S 462,7,S 488,7,S 509,8,S|2:-67,8,S -45,7,S -22,7,S 3,112,S 132,10,S 160,30,S 208,28,S 254,63,S 339,54,S 411,33,S 462,7,S 488,7,S 509,8,S|3:-66,7,S -45,7,S -22,7,S 3,111,S 132,10,S 160,30,S 208,28,S 254,64,S 339,54,S 411,33,S 462,7,S 488,7,S 509,7,S|4:-66,7,S -45,7,S -22,7,S 3,111,S 132,10,S 160,30,S 208,28,S 255,63,S 340,53,S 411,33,S 462,7,S 488,7,S 509,7,S|5:-66,28,S -22,2,S 2,112,S 132,10,S 160,30,S 208,28,S 255,63,S 341,52,S 411,33,S 462,7,S 488,7,S 509,7,S|6:-66,28,S -22,2,S 2,112,S 132,10,S 160,30,S 208,28,S 255,63,S 342,51,S 411,33,S 462,7,S" +
        " 488,7,S 509,7,S|7:-66,28,S -22,2,S 46,66,S 112,1,G 132,10,S 160,30,S 208,28,S 256,62,S 343,50,S 411,33,S 462,7,S 488,7,S 509,7,S|8:-66,28,S -22,2,S 46,65,S 126,27,S 160,30,S 208,3,S 225,15,S 245,73,S 332,61,S 411,33,S 462,7,S 488,7,S 509,7,S|9:-66,28,S -22,2,S 46,64,S 126,27,S 160,30,S 208,3,S 225,15,S 245,73,S 332,14,S 347,46,S 411,33,S 462,7,S 488,7,S 509,7,S|10:-66,28,S -22,2,S 38,26,S 160,11,S 217,2,S 303,1,R 304,16,S 411,33,S 462,7,S 488,7,S 509,7,S|11:-66,28,S -22,2,S 38,26,S 160,11,S 305,16,S 411,33,S 462,7,S 488,7,S 509,7,S|12:-22,2,S 38,25,S 160,11,S 305,16,S 411,33,S 462,7,S 488,7,S 509,7,S|13:-22,2,S 38,25,S 131,1,S 160,11,S 268,25,S 305,17,S 411,33,S 462,7,S 488,7,S 509,7,S|14:-22,2,S 38,26,S 130,12,S 160,11,S 226,11,S 268,25,S 305,18,S 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|15:-22,2,S 38,26,S 130,12,S 160,11,S 226,12,S 268,25,S 305,19,S 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|16:-22,2,S 38,26,S 129,13,S 160,11,S 226,13,S 268,25,S 305,19,S 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|17:-22,2,S 38,26,S 129,13,S 160,11,S 226,14,S 268,25,S 305,20,S 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|18:-22,2,S 38,26,S 128,14,S 160,11,S 226,14,S 268,25,S 305,21,S 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|19:-22,2,S 38,26,S 127,15,S 160,11,S 226,15,S 268,25,S 305,22,S 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|20:-22,2,S 38,26,S 126,16,S 160,11,S 226,16,S 268,25,S 305,23,S 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|21:-22,2,S 38,26,S 125,17,S 160,11,S 226,17,S 268,25,S 305,24,S 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|22:-22,2,S 38,26,S 124,18,S 160,11,S 226,18,S 268,25,S 305,27,S 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|23:-22,2,S 38,26,S 123,19,S 160,11,S 226,19,S 268,25,S 305,28,S 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|24:-22,2,S 38,25,S 121,21,S 160,11,S 227,19,S 268,25,S 305,30,S 383,10,S 411,33,S 462,7,S 488,7,S 509,7,S|25:-22,2,S 38,25,S 118,24,S 160,11,S 227,23,S 268,25,S 305,33,S 383,10,S 411,33,S 462,7,S 488,7,S 509,7,S|26:-22,2,S 38,26,S 116,26,S 160,11,S 226,26,S 268,25,S 305,36,S 382,11,S 411,33,S 462,7,S 488,7,S 509,7,S|27:-22,2,S 38,26,S 112,31,S 159,12,S 225,31,S 268,25,S 304,41,S 381,13,S 411,34,S 462,7,S 488,7,S 509,7,S|28:-22,2,S 38,431,S 488,7,S 509,7,S|29:-22,2,S 38,431,S 488,7,S 509,7,S|30:-22,491,S 488,7,S 509,7,S|31:-22,491,S 488,7,S 509,7,S|32:-22,491,S 488,7,S 509,7,S|33:-22,491,S 488,7,S 509,7,S|34:-22,491,S 488,7,S 509,7,S|35:488,7,S 509,7,S|36:488,7,S 509,7,S|37:488,7,S 509,7,S|38:488,7,S 509,7,S|39:488,7,S 509,8,S|40:488,7,S 509,8,S|41:488,7,S 509,8,S|42:487,8,S 509,8,S|43:486,9,S 509,8,S|44:485,10,S 509,8,S|45:481,14,S 509,8,S|46:474,21,S 510,7,S|47:473,22,S 509,8,S|48:473,22,S 509,8,S|49:473,21,S 509,8,S|50:473,20,S 509,8,S|51:473,19,S 508,9,S|52:473,15,S 488,1,G 507,10,S|53:473,8,S 481,1,G 507,10,S|54:473,7,S 506,10,S|55:473,7,S 504,12,S|56:473,7,S 502,14,S|57:473,7,S 500,16,S|58:473,42,S|59:473,41,S|60:473,41,S|61:473,40,S|62:473,38,S|63:473,36,S|64:473,34,S";
    const string PlatData = "-55:65,5,P 406,4,P 445,3,P|-53:70,5,P 406,4,P 447,3,P|-51:65,5,P 324,5,P 406,4,P 445,3,P|-49:70,5,P 329,5,P 406,4,P 447,3,P|-47:65,5,P 325,4,P 406,4,P 445,3,P|-45:329,5,P 406,4,P 447,3,P|-43:65,5,P 324,5,P 406,4,P 445,3,P|-41:70,5,P 329,5,P 406,4,P 447,3,P|-39:324,5,P 406,4,P 445,3,P|-37:70,5,P 329,5,P 406,4,P 447,3,P|-35:65,5,P 324,5,P 406,4,P 445,3,P|-33:329,5,P 406,4,P 447,3,P|-31:65,5,P 324,5,P 406,4,P 445,3,P|-29:70,5,P 329,5,P 406,4,P 447,3,P|-27:65,5,P 324,5,P 406,4,P 445,3,P|-26:409,2,P 447,2,P|-25:70,5,P 329,5,P|-23:324,5,P|-3:324,5,P|-1:329,5,P|1:324,5,P|3:329,5,P|5:324,5,P|7:329,5,P|9:110,6,P 121,5,P 190,18,P 318,14,P";
    const string LiqData = "-58:12,33,W 142,10,L 173,3,L 262,26,W 355,3,L 364,3,L 396,10,L 450,9,W|-57:12,33,W 142,10,L 173,3,L 262,26,W 355,3,L 364,3,L 396,10,L 450,9,W|-25:14,29,L 95,13,L 262,29,L 418,17,L|-24:14,29,L 95,13,L 262,29,L 418,17,L|8:211,14,L|9:211,14,L";
    const string DecoData = "-86:-48,1,c -31,1,c 483,1,c 490,1,b|-82:-37,1,g|-80:-43,1,g|-78:494,1,f|-56:70,1,e 164,1,c 166,1,e 170,1,d 179,1,c 353,1,b 367,1,c 408,1,b 449,1,c|-55:81,1,a 253,2,c 344,1,d 381,1,e|-54:295,1,a|-53:59,1,g 61,2,f 336,1,c|-52:164,1,g 165,1,f 177,1,f 315,1,a 325,1,c|-51:450,1,g|-49:243,1,b 319,1,h|-42:382,1,c|-41:237,1,a|-39:11,1,h 24,1,f 30,1,f 269,1,g 289,1,f 292,1,f 373,1,h|-36:236,1,c|-28:82,1,e|-27:3,1,b|-26:-2,1,g 244,1,f 393,1,h 394,1,f 499,1,h|-23:43,1,c 87,1,c 109,1,b 242,1,b 247,1,a 302,1,d 396,1,c 405,2,c 439,1,d 460,1,a 478,1,b 481,1,e 492,1,c 499,1,b 503,1,e|-20:477,1,g|-19:511,1,b|-18:-52,1,f|-17:-11,1,h|-16:-54,1,f|-13:503,1,a|-11:-11,1,d 500,1,b|-8:238,1,b|-7:80,1,h|-6:23,1,f 88,1,h 89,1,f 260,1,g 264,1,g 281,1,h 422,1,h 435,1,f 441,1,f|-5:-60,1,g 257,1,g 315,1,h|-1:236,1,b|0:337,1,c|2:317,1,h|4:339,1,a|7:113,1,c 131,1,g 251,1,h|10:82,1,a 87,1,b 188,1,b 229,1,c 248,1,e 272,1,b 276,1,b 292,1,a 302,1,c 334,1,c 339,1,a 341,1,c 344,1,d 345,1,c 347,1,b 350,1,b 358,1,c 359,1,e 382,1,c|13:132,1,f 139,1,f 230,1,g 232,1,h|16:239,1,f|26:253,1,g 304,1,h|27:71,1,g 100,1,g 111,1,g 150,1,f 176,1,g 185,1,g 197,1,h 205,1,h 262,1,f 351,1,h 357,1,h 360,1,f 376,2,g 398,1,h 406,1,h 447,1,g 451,1,g 452,1,h";
    static readonly string[] DecoNames = { "deco_grass_1", "deco_grass_2", "deco_grass_3", "deco_pebbles_1", "deco_pebbles_2", "deco_roots_1", "deco_roots_2", "deco_roots_3" };
    const string LowCeilData = "12:268,25,S";
    // cases peintes par la 1re version du menu (effacées avant de repeindre)
    const string OldData = "-93:-57,34,X 473,35,X|-92:-60,37,X 473,37,X|-91:-61,38,X 473,38,X|-90:-63,40,X 473,40,X|-89:-64,41,X 473,41,X|-88:-64,41,X 473,42,X|-87:-65,42,X 473,42,X|-86:-66,17,X -48,1,X -31,8,X 473,7,X 491,1,X 500,16,X|-85:-66,14,X -30,7,X 473,7,X 502,14,X|-84:-66,12,X -30,7,X 473,7,X 504,12,X|-83:-66,11,X -30,7,X 473,8,X 505,11,X|-82:-67,10,X -37,1,X -31,8,X 473,8,X 507,9,X|-81:-67,10,X -38,15,X 473,15,X 508,8,X|-80:-67,9,X -43,20,X 473,19,X 508,8,X|-79:-67,8,X -44,21,X 473,21,X 509,7,X|-78:-67,8,X -44,21,X 473,21,X 509,7,X|-77:-67,8,X -45,22,X 473,22,X 509,7,X|-76:-67,8,X -45,22,X 473,22,X 509,7,X|-75:-67,7,X -45,21,X 474,21,X 509,7,X|-74:-67,8,X -45,14,X 481,14,X 509,7,X|-73:-67,8,X -45,10,X 485,10,X 509,7,X|-72:-67,8,X -45,8,X 487,8,X 509,7,X|-71:-67,8,X -45,8,X 487,8,X 509,7,X|-70:-67,8,X -45,7,X 488,7,X 509,7,X|-69:-67,8,X -45,7,X 488,7,X 509,7,X|-68:-67,8,X -45,7,X 488,7,X 509,7,X|-67:-66,7,X -45,7,X 488,7,X 509,7,X|-66:-66,7,X -45,7,X 488,7,X 509,7,X|-65:-66,7,X -45,7,X 488,7,X 509,7,X|-64:-66,7,X -45,7,X 488,7,X 509,7,X|-63:-66,7,X -45,7,X -22,491,X 488,7,X 509,7,X|-62:-66,7,X -45,7,X -22,491,X 488,7,X 509,7,X|-61:-66,7,X -45,7,X -22,491,X 488,7,X 509,7,X|-60:-66,7,X -45,7,X -22,491,X 488,7,X 509,7,X|-59:-66,7,X -45,7,X -22,491,X 488,7,X 509,7,X|-58:-66,7,X -45,7,X -22,491,X 488,7,X 509,7,X|-57:-66,7,X -45,7,X -22,491,X 488,7,X 509,7,X|-56:-66,7,X -45,7,X -22,28,X 11,1,X 18,3,X 22,1,X 26,1,X 28,6,X 41,2,X 53,1,X 72,1,X 75,1,X 80,63,X 158,3,X 176,2,X 180,1,X 198,1,X 206,50,X 280,1,X 287,59,X 351,2,X 358,1,X 363,1,X 368,1,X 380,15,X 409,1,X 411,35,X 452,1,X 462,7,X 488,7,X 509,7,X|-55:-66,7,X -45,7,X -22,24,X 18,2,X 41,2,X 65,5,X 82,60,X 192,6,X 207,46,X 292,50,X 382,11,X 395,5,X 411,33,X 446,5,X 462,7,X 488,7,X 509,7,X|-54:-66,7,X -45,7,X -22,22,X 82,60,X 208,43,X 298,41,X 383,10,X 411,33,X 462,7,X 488,7,X 509,7,X|-53:-66,7,X -45,7,X -22,19,X 61,1,X 70,5,X 82,60,X 198,6,X 208,40,X 298,37,X 383,10,X 400,5,X 411,33,X 451,5,X 462,7,X 488,7,X 509,7,X|-52:-66,7,X -45,7,X -22,17,X 54,10,X 82,60,X 171,2,X 208,38,X 330,4,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|-51:-66,7,X -45,7,X -22,16,X 54,10,X 65,5,X 82,60,X 160,30,X 192,6,X 208,37,X 324,5,X 382,11,X 395,5,X 411,33,X 446,5,X 462,7,X 488,7,X 509,7,X|-50:-66,7,X -45,7,X -22,15,X 54,10,X 82,60,X 160,30,X 208,36,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|-49:-66,7,X -45,7,X -22,13,X 54,10,X 70,5,X 82,60,X 160,30,X 198,6,X 208,35,X 306,1,X 329,5,X 382,11,X 400,5,X 411,33,X 451,5,X 462,7,X 488,7,X 509,7,X|-48:-66,7,X -45,7,X -22,12,X 54,10,X 82,60,X 160,30,X 208,34,X 305,22,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|-47:-66,7,X -45,7,X -22,11,X 54,10,X 65,5,X 82,60,X 150,1,X 160,30,X 192,6,X 208,33,X 305,24,X 382,11,X 395,5,X 411,33,X 446,5,X 462,7,X 488,7,X 509,7,X|-46:-66,7,X -45,7,X -22,11,X 54,10,X 82,71,X 160,30,X 208,33,X 305,19,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|-45:-66,7,X -45,7,X -22,10,X 54,10,X 70,5,X 82,71,X 160,30,X 198,6,X 208,32,X 305,19,X 329,5,X 382,11,X 400,5,X 411,33,X 451,5,X" +
        " 462,7,X 488,7,X 509,7,X|-44:-66,7,X -45,7,X -22,10,X 54,10,X 82,60,X 160,30,X 208,31,X 305,18,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|-43:-66,7,X -45,7,X -22,10,X 54,10,X 65,5,X 82,60,X 160,30,X 192,6,X 208,31,X 305,17,X 324,5,X 382,11,X 395,5,X 411,33,X 446,5,X 462,7,X 488,7,X 509,7,X|-42:-66,7,X -45,7,X -22,9,X 54,10,X 82,60,X 160,30,X 208,30,X 305,17,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|-41:-66,7,X -45,7,X -22,8,X 54,10,X 82,60,X 160,30,X 198,6,X 208,29,X 305,16,X 329,5,X 383,10,X 400,5,X 411,33,X 451,5,X 462,7,X 488,7,X 509,7,X|-40:-66,7,X -45,7,X -22,8,X 54,10,X 82,60,X 160,30,X 208,29,X 305,16,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|-39:-66,7,X -45,7,X -22,7,X 22,1,X 53,11,X 82,60,X 160,30,X 192,6,X 208,29,X 266,1,X 295,1,X 304,16,X 324,5,X 351,1,X 361,1,X 381,12,X 395,5,X 411,33,X 446,5,X 462,7,X 488,7,X 509,7,X|-38:-66,7,X -45,7,X -22,7,X 7,57,X 82,60,X 150,1,X 160,30,X 208,29,X 258,61,X 346,47,X 411,33,X 462,7,X 488,7,X 509,7,X|-37:-66,7,X -45,7,X -22,7,X 6,58,X 82,60,X 149,41,X 198,6,X 208,29,X 257,62,X 329,5,X 345,48,X 400,5,X 411,33,X 451,5,X 462,7,X 488,7,X 509,7,X|-36:-66,7,X -45,7,X -22,7,X 5,59,X 82,60,X 149,41,X 208,28,X 256,62,X 343,50,X 411,33,X 462,7,X 488,7,X 509,7,X|-35:-66,7,X -45,7,X -22,7,X 4,60,X 65,5,X 82,60,X 160,30,X 192,6,X 208,28,X 255,63,X 324,5,X 341,52,X 395,5,X 411,33,X 446,5,X 462,7,X 488,7,X 509,7,X|-34:-66,7,X -45,7,X -22,7,X 3,61,X 82,60,X 160,30,X 208,28,X 255,63,X 340,53,X 411,33,X 462,7,X 488,7,X 509,7,X|-33:-66,7,X -45,7,X -22,7,X 3,61,X 70,5,X 82,60,X 160,30,X 198,6,X 208,28,X 255,63,X 329,5,X 340,53,X 400,5,X 411,33,X 451,5,X 462,7,X 488,7,X 509,7,X|-32:-66,7,X -45,7,X -22,7,X 3,61,X 82,60,X 160,30,X 208,28,X 254,64,X 339,54,X 411,33,X 462,7,X 488,7,X 509,7,X|-31:-67,8,X -45,7,X -22,7,X 3,61,X 65,5,X 82,60,X 160,30,X 192,6,X 208,28,X 254,63,X 324,5,X 339,54,X 395,5,X 411,33,X 446,5,X 462,7,X 488,7,X 509,8,X|-30:-67,8,X -45,7,X -22,7,X 3,61,X 82,60,X 160,30,X 208,28,X 254,63,X 338,55,X 411,33,X 462,33,X 509,8,X|-29:-67,8,X -45,7,X -22,7,X 3,61,X 70,5,X 82,61,X 160,30,X 198,6,X 208,28,X 254,63,X 329,5,X 338,55,X 400,5,X 411,33,X 451,5,X 462,33,X 509,8,X|-28:-67,8,X -45,7,X -22,7,X 3,61,X 83,70,X 160,30,X 208,28,X 255,61,X 337,56,X 411,33,X 462,33,X 509,8,X|-27:-68,9,X -45,7,X -22,7,X 3,61,X 65,5,X 83,70,X 160,30,X 192,6,X 208,28,X 255,61,X 324,5,X 337,56,X 404,5,X 411,33,X 448,5,X 462,33,X 509,9,X|-26:-69,10,X -45,7,X -22,7,X -2,1,X 5,59,X 83,59,X 145,1,X 149,1,X 160,30,X 208,28,X 256,60,X 336,57,X 404,1,X 409,35,X 453,2,X 462,33,X 505,1,X 509,10,X|-25:-70,11,X -45,7,X -22,8,X -10,74,X 70,5,X 84,58,X 160,30,X 198,6,X 208,32,X 244,5,X 253,62,X 329,5,X 336,71,X 411,40,X 455,65,X|-24:-73,13,X -45,7,X -22,8,X -10,75,X 85,57,X 160,30,X 208,32,X 244,5,X 253,62,X 336,71,X 411,40,X 455,67,X|-23:-74,14,X -46,8,X -22,7,X 48,1,X 52,13,X 86,1,X 98,2,X 103,2,X 111,31,X 160,30,X 192,6,X 208,29,X 244,1,X 256,1,X 258,1,X 275,1,X 284,2,X 294,1,X 300,1,X 303,12,X 324,5,X 336,58,X 432,1,X 435,1,X 444,1,X 46" +
        "2,1,X 469,1,X 500,1,X 503,1,X 510,14,X|-22:-74,14,X -46,8,X -22,8,X 54,11,X 114,28,X 160,30,X 208,29,X 305,10,X 336,57,X 510,14,X|-21:-74,14,X -47,9,X -22,9,X 54,12,X 117,25,X 160,30,X 198,6,X 208,30,X 305,10,X 336,57,X 510,14,X|-20:-74,13,X -48,10,X -22,9,X 54,12,X 120,22,X 152,1,X 156,1,X 159,31,X 208,30,X 305,10,X 336,57,X 464,1,X 497,1,X 511,13,X|-19:-74,12,X -48,10,X -22,10,X 54,12,X 123,19,X 149,41,X 192,6,X 208,31,X 305,10,X 336,57,X 462,36,X 512,12,X|-18:-74,11,X -52,1,X -49,11,X -22,10,X 54,12,X 115,5,X 123,19,X 149,41,X 208,32,X 305,10,X 336,57,X 462,37,X 512,12,X|-17:-74,9,X -52,14,X -22,12,X 54,13,X 124,18,X 158,1,X 160,30,X 198,6,X 208,34,X 305,10,X 336,57,X 462,39,X 514,10,X|-16:-74,7,X -54,15,X -22,12,X 54,14,X 120,22,X 160,30,X 208,34,X 305,10,X 336,57,X 462,41,X 517,7,X|-15:-74,7,X -54,15,X -22,13,X 54,14,X 127,15,X 160,30,X 192,6,X 208,34,X 305,10,X 336,57,X 462,42,X 517,7,X|-14:-74,8,X -53,14,X -22,13,X 54,15,X 115,5,X 128,14,X 160,30,X 208,35,X 305,10,X 336,57,X 462,42,X 516,8,X|-13:-74,8,X -53,14,X -22,13,X 54,16,X 129,13,X 160,30,X 198,6,X 208,35,X 305,10,X 336,57,X 462,41,X 516,8,X|-12:-74,9,X -52,14,X -22,12,X 54,18,X 120,5,X 129,13,X 160,30,X 208,34,X 305,10,X 336,57,X 462,7,X 488,14,X 513,11,X|-11:-74,11,X -50,12,X -22,12,X 54,18,X 129,13,X 145,1,X 160,30,X 192,6,X 208,32,X 305,10,X 336,57,X 462,7,X 488,12,X 513,11,X|-10:-74,13,X -48,10,X -22,10,X 54,20,X 115,5,X 130,23,X 160,30,X 208,32,X 305,10,X 336,57,X 462,7,X 488,10,X 512,12,X|-9:-74,13,X -48,10,X -22,10,X 54,21,X 131,22,X 160,30,X 198,6,X 208,31,X 305,10,X 329,5,X 336,57,X 462,7,X 488,10,X 510,14,X|-8:-74,14,X -47,9,X -22,9,X 54,24,X 79,1,X 120,5,X 131,11,X 160,30,X 208,30,X 305,10,X 336,57,X 462,7,X 488,9,X 510,14,X|-7:-73,13,X -46,8,X -22,9,X 54,27,X 132,10,X 160,30,X 192,6,X 208,30,X 305,10,X 324,5,X 336,57,X 462,7,X 488,8,X 510,13,X|-6:-73,13,X -46,8,X -22,8,X 19,1,X 53,29,X 115,5,X 132,10,X 160,30,X 208,29,X 268,1,X 274,1,X 289,1,X 299,1,X 304,11,X 336,57,X 414,1,X 431,1,X 442,1,X 462,7,X 488,7,X 510,13,X|-5:-72,13,X -45,7,X -22,8,X 7,103,X 132,10,X 160,30,X 198,6,X 208,29,X 259,56,X 329,5,X 336,57,X 412,31,X 462,7,X 488,7,X 510,11,X|-4:-70,11,X -45,7,X -22,8,X 6,105,X 120,5,X 132,10,X 160,30,X 208,29,X 257,59,X 336,57,X 411,33,X 462,7,X 488,7,X 509,11,X|-3:-68,9,X -45,7,X -22,7,X 5,109,X 132,10,X 160,30,X 192,6,X 208,29,X 256,60,X 324,5,X 336,57,X 411,33,X 462,7,X 488,7,X 509,10,X|-2:-68,9,X -45,7,X -22,7,X 4,110,X 115,5,X 132,10,X 160,30,X 208,29,X 255,61,X 337,56,X 411,33,X 462,7,X 488,7,X 509,9,X|-1:-67,8,X -45,7,X -22,7,X 3,111,X 132,10,X 149,41,X 198,6,X 208,28,X 255,62,X 329,5,X 337,56,X 411,33,X 462,7,X 488,7,X 509,8,X|0:-67,8,X -45,7,X -22,7,X 3,111,X 120,5,X 132,10,X 149,41,X 208,28,X 254,63,X 338,55,X 411,33,X 462,7,X 488,7,X 509,8,X|1:-67,8,X -45,7,X -22,7,X 3,112,X 132,10,X 152,2,X 160,30,X 192,6,X 208,28,X 254,63,X 324,5,X 338,55,X 411,33,X 462,7,X 488,7,X 509,8,X|2:-67,8,X -45,7,X -22,7,X 3,117,X 132,10,X 160,30,X 208,28,X 254,63,X 339,54,X 411" +
        ",33,X 462,7,X 488,7,X 509,8,X|3:-66,7,X -45,7,X -22,7,X 3,111,X 132,10,X 160,30,X 198,6,X 208,28,X 254,64,X 329,5,X 339,54,X 411,33,X 462,7,X 488,7,X 509,7,X|4:-66,7,X -45,7,X -22,7,X 3,111,X 120,5,X 132,10,X 160,30,X 208,28,X 255,63,X 340,53,X 411,33,X 462,7,X 488,7,X 509,7,X|5:-66,28,X -22,2,X 2,112,X 132,10,X 160,30,X 192,6,X 208,28,X 255,63,X 324,5,X 341,52,X 411,33,X 462,7,X 488,7,X 509,7,X|6:-66,28,X -22,2,X 2,112,X 115,5,X 132,10,X 160,30,X 208,28,X 255,63,X 342,51,X 411,33,X 462,7,X 488,7,X 509,7,X|7:-66,28,X -22,2,X 46,67,X 126,1,X 132,10,X 145,1,X 160,30,X 198,6,X 208,28,X 238,1,X 249,1,X 256,62,X 329,5,X 343,50,X 411,33,X 462,7,X 488,7,X 509,7,X|8:-66,28,X -22,2,X 46,65,X 126,27,X 160,32,X 208,32,X 245,73,X 332,61,X 411,33,X 462,7,X 488,7,X 509,7,X|9:-66,28,X -22,2,X 46,107,X 160,80,X 245,73,X 332,14,X 347,46,X 411,33,X 462,7,X 488,7,X 509,7,X|10:-66,28,X -22,2,X 38,26,X 69,1,X 86,4,X 102,1,X 145,1,X 160,11,X 173,1,X 175,1,X 186,2,X 210,1,X 216,2,X 230,1,X 235,1,X 246,1,X 265,1,X 271,6,X 286,1,X 294,1,X 296,1,X 298,1,X 302,18,X 332,1,X 341,1,X 343,1,X 364,1,X 368,3,X 377,1,X 383,1,X 411,33,X 462,7,X 488,7,X 509,7,X|11:-66,28,X -22,2,X 38,26,X 88,1,X 160,11,X 216,2,X 304,17,X 411,33,X 462,7,X 488,7,X 509,7,X|12:-22,2,X 38,25,X 160,11,X 305,16,X 411,33,X 462,7,X 488,7,X 509,7,X|13:-22,2,X 38,25,X 131,1,X 160,11,X 305,17,X 385,1,X 389,1,X 411,33,X 462,7,X 488,7,X 509,7,X|14:-22,2,X 38,26,X 130,12,X 160,11,X 226,12,X 305,18,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|15:-22,2,X 38,26,X 130,12,X 160,11,X 226,12,X 305,19,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|16:-22,2,X 38,26,X 129,13,X 160,11,X 226,13,X 305,19,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|17:-22,2,X 38,26,X 128,14,X 160,11,X 226,14,X 305,20,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|18:-22,2,X 38,26,X 128,14,X 160,11,X 226,14,X 305,21,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|19:-22,2,X 38,26,X 127,15,X 160,11,X 226,15,X 305,22,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|20:-22,2,X 38,26,X 126,16,X 160,11,X 226,16,X 305,23,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|21:-22,2,X 38,26,X 125,17,X 160,11,X 226,17,X 305,24,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|22:-22,2,X 38,26,X 124,18,X 160,11,X 226,18,X 305,27,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|23:-22,2,X 38,26,X 123,19,X 160,11,X 226,19,X 305,28,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|24:-22,2,X 38,26,X 121,21,X 160,11,X 227,19,X 305,30,X 383,10,X 411,33,X 462,7,X 488,7,X 509,7,X|25:-22,2,X 38,25,X 118,24,X 160,11,X 227,23,X 305,33,X 383,10,X 411,33,X 462,7,X 488,7,X 509,7,X|26:-22,2,X 38,26,X 116,26,X 160,11,X 226,26,X 255,1,X 305,36,X 382,11,X 411,33,X 462,7,X 488,7,X 509,7,X|27:-22,2,X 38,26,X 81,1,X 104,1,X 106,1,X 112,31,X 159,12,X 182,1,X 188,1,X 193,1,X 203,1,X 210,1,X 225,31,X 288,1,X 303,42,X 349,1,X 370,1,X 376,1,X 381,13,X 411,34,X 462,7,X 488,7,X 509,7,X|28:-22,2,X 38,431,X 488,7,X 509,7,X|29:-22,2,X 38,431,X 488,7,X 509,7,X|30:-22,491,X 488,7,X 509,7,X|31:-22,491,X 488,7,X 509,7,X|32:-22," +
        "491,X 488,7,X 509,7,X|33:-22,491,X 488,7,X 509,7,X|34:-22,491,X 488,7,X 509,7,X|35:488,7,X 509,7,X|36:488,7,X 509,7,X|37:488,7,X 509,7,X|38:488,7,X 509,7,X|39:488,7,X 509,8,X|40:488,7,X 509,8,X|41:488,7,X 509,8,X|42:487,8,X 509,8,X|43:486,9,X 509,8,X|44:485,10,X 509,8,X|45:481,14,X 509,8,X|46:474,21,X 509,8,X|47:473,22,X 509,8,X|48:473,22,X 509,8,X|49:473,21,X 509,8,X|50:473,20,X 509,8,X|51:473,19,X 508,9,X|52:473,16,X 507,10,X|53:473,9,X 507,10,X|54:473,7,X 506,10,X|55:473,7,X 504,12,X|56:473,7,X 502,14,X|57:473,7,X 488,1,X 496,1,X 500,16,X|58:473,42,X|59:473,41,X|60:473,41,X|61:473,40,X|62:473,38,X|63:473,36,X|64:473,34,X";
    static readonly Vector2Int[] OldButtons = { new Vector2Int(11, -23), new Vector2Int(49, -23), new Vector2Int(79, -56), new Vector2Int(90, -23), new Vector2Int(64, 10), new Vector2Int(208, 10), new Vector2Int(228, 10), new Vector2Int(300, 10), new Vector2Int(272, -23), new Vector2Int(284, -56), new Vector2Int(377, -56), new Vector2Int(398, -56), new Vector2Int(459, -56) };
    static readonly GroupDef[] Groups = {
        new GroupDef("L8_E_Trappe", ActivablePlatforms.CollisionMode.Sol, ActivablePlatforms.State.Active, ActivablePlatforms.State.Cachee, false, "-25:-14,4,X|-24:-14,4,X"),
        new GroupDef("L8_E_Pont", ActivablePlatforms.CollisionMode.Plateforme, ActivablePlatforms.State.Cachee, ActivablePlatforms.State.Cachee, true, "-56:11,35,X"),
        new GroupDef("L8_P_Porte", ActivablePlatforms.CollisionMode.Sol, ActivablePlatforms.State.Active, ActivablePlatforms.State.Cachee, false, "10:136,2,X|11:136,2,X|12:136,2,X|13:136,2,X"),
        new GroupDef("L8_E2_Trappe", ActivablePlatforms.CollisionMode.Sol, ActivablePlatforms.State.Active, ActivablePlatforms.State.Cachee, false, "8:240,5,X|9:240,5,X"),
        new GroupDef("L8_E2_TrappeC", ActivablePlatforms.CollisionMode.Sol, ActivablePlatforms.State.Active, ActivablePlatforms.State.Cachee, false, "-25:249,4,X|-24:249,4,X"),
        new GroupDef("L8_C_Porte", ActivablePlatforms.CollisionMode.Sol, ActivablePlatforms.State.Active, ActivablePlatforms.State.Cachee, false, "10:386,2,X|11:386,2,X|12:386,2,X|13:386,2,X"),
        new GroupDef("L8_H_PorteA", ActivablePlatforms.CollisionMode.Sol, ActivablePlatforms.State.Active, ActivablePlatforms.State.Cachee, false, "-23:470,2,X|-22:470,2,X|-21:470,2,X|-20:470,2,X"),
        new GroupDef("L8_H_PorteB", ActivablePlatforms.CollisionMode.Sol, ActivablePlatforms.State.Active, ActivablePlatforms.State.Cachee, false, "-23:475,2,X|-22:475,2,X|-21:475,2,X|-20:475,2,X"),
    };
    static readonly ButtonDef[] Buttons = {
        new ButtonDef(14, 10, TileButton.Mode.Verrou, TileButton.Activateur.TousLesJoueurs, false, "Fait descendre le poison tout en bas", new string[] {  }, new string[] { "Poison.Descendre" }, new string[] {  }),
        new ButtonDef(49, -23, TileButton.Mode.Verrou, TileButton.Activateur.Fire, false, "E : Feu seulement, ouvre la trappe", new string[] {  }, new string[] { "L8_E_Trappe.Deactivate" }, new string[] {  }),
        new ButtonDef(48, -56, TileButton.Mode.Verrou, TileButton.Activateur.Water, false, "E : Eau seulement, pont pour Feu", new string[] { "L8_E_Pont" }, new string[] {  }, new string[] {  }),
        new ButtonDef(64, 10, TileButton.Mode.Verrou, TileButton.Activateur.TousLesJoueurs, false, "P : fait redescendre le poison", new string[] {  }, new string[] { "Poison.Descendre" }, new string[] {  }),
        new ButtonDef(100, 10, TileButton.Mode.Pression, TileButton.Activateur.TousLesJoueurs, true, "P : porte ouverte tant que quelque chose appuie (la caisse)", new string[] {  }, new string[] { "L8_P_Porte.Deactivate" }, new string[] { "L8_P_Porte.Activate" }),
        new ButtonDef(300, 10, TileButton.Mode.Verrou, TileButton.Activateur.TousLesJoueurs, false, "E2 : au bout du passage etroit, ouvre la trappe", new string[] {  }, new string[] { "L8_E2_Trappe.Deactivate" }, new string[] {  }),
        new ButtonDef(298, -23, TileButton.Mode.Verrou, TileButton.Activateur.TousLesJoueurs, false, "E2 : ouvre la trappe du bas", new string[] {  }, new string[] { "L8_E2_TrappeC.Deactivate" }, new string[] {  }),
        new ButtonDef(378, 10, TileButton.Mode.Verrou, TileButton.Activateur.TousLesJoueurs, false, "C : poison en bas + porte du H", new string[] {  }, new string[] { "Poison.Descendre", "L8_C_Porte.Deactivate" }, new string[] {  }),
        new ButtonDef(395, -56, TileButton.Mode.Verrou, TileButton.Activateur.Fire, false, "H : cle du Feu (dans la lave)", new string[] {  }, new string[] { "L8_H_PorteA.Deactivate" }, new string[] {  }),
        new ButtonDef(460, -56, TileButton.Mode.Verrou, TileButton.Activateur.Water, false, "H : cle de l'Eau (dans l'eau)", new string[] {  }, new string[] { "L8_H_PorteB.Deactivate" }, new string[] {  }),
    };
    static readonly MoverDef[] Movers = {
        new MoverDef("L8_P_Ascenseur", 116, 120, -23, 0, 32, 3.0f, 1.0f),
        new MoverDef("L8_E2_Bac", 259, 261, -56, 26, 0, 2.5f, 1.0f),
        new MoverDef("L8_C_Ascenseur", 320, 324, -21, 0, 16, 3.0f, 0.5f),
        new MoverDef("L8_H_Bac", 415, 417, -23, 20, 0, 2.5f, 1.0f),
    };
    static readonly RectInt[] Crumbles = {
        new RectInt(70, -45, 5, 1),
        new RectInt(65, -39, 5, 1),
        new RectInt(70, -33, 5, 1),
        new RectInt(149, 0, 11, 1),
        new RectInt(142, -9, 11, 1),
        new RectInt(149, -18, 11, 1),
        new RectInt(142, -27, 11, 1),
        new RectInt(149, -36, 11, 1),
        new RectInt(142, -45, 11, 1),
        new RectInt(263, -23, 6, 1),
        new RectInt(270, -23, 6, 1),
        new RectInt(277, -23, 6, 1),
        new RectInt(284, -23, 6, 1),
    };
    static readonly Vector2Int[] Crates = { new Vector2Int(70, 10) };
    static readonly WindDef[] Winds = {
        new WindDef("Courant bas I", 142, 159, 1, 7, new Vector2(0, -1), 9f),
        new WindDef("Courant gauche tunnel", 160, 189, -56, -52, new Vector2(-1, 0), 2.5f),
        new WindDef("Courant haut T", 190, 207, -56, 9, new Vector2(0, 1), 7f),
        new WindDef("Courant droite T", 208, 225, 10, 15, new Vector2(1, 0), 5f),
    };
    static readonly RiseDef[] RiseZones = {
        new RiseDef(64, 70, -56, -53, -26.5f, 1.3f),
        new RiseDef(326, 330, -52, -49, 6.5f, 1.2f),
    };
    static readonly Vector2Int[] Checkpoints = { new Vector2Int(-8, -23), new Vector2Int(8, -56), new Vector2Int(58, -56), new Vector2Int(88, -23), new Vector2Int(95, 10), new Vector2Int(145, 10), new Vector2Int(185, -56), new Vector2Int(209, 10), new Vector2Int(250, 10), new Vector2Int(256, -23), new Vector2Int(256, -56), new Vector2Int(318, -52), new Vector2Int(340, 10), new Vector2Int(400, -23) };
    const float PoisonStart = 4.5f;
    static readonly RectInt Goal = new RectInt(497, -23, 12, 4);
    [MenuItem("Tools/Tilemaps/Niveau 8/Construire le logo EPITECH")]
    public static void Build()
    {
        var grid = FindGrid();
        if (grid == null) { Debug.LogError("[Niveau 8] Pas de Grid dans la scène : ouvre Level8Secret."); return; }
        if (!grid.gameObject.scene.name.Contains("Level8"))
            if (!EditorUtility.DisplayDialog("Niveau 8", $"La scène ouverte est « {grid.gameObject.scene.name} ». Construire quand même le logo EPITECH dedans ?", "Oui", "Annuler"))
                return;

        var solTile = Load<TileBase>("Sol");
        var platTile = Load<TileBase>("Plateforme");
        var lave = Load<TileBase>("Lave");
        var eau = Load<TileBase>("Eau");
        var slopeR = Load<TileBase>("Pentes/slope_1x1_monte_droite");
        var slopeG = Load<TileBase>("Pentes/slope_1x1_monte_gauche");
        var verrou = Load<TileBase>("Interactifs/Bouton_Verrou");
        var pression = Load<TileBase>("Interactifs/Bouton_Pression");
        if (solTile == null || platTile == null || lave == null || eau == null || slopeR == null || verrou == null || pression == null)
        {
            Debug.LogError("[Niveau 8] Tiles introuvables : lance d'abord Tools > Tilemaps > 1 et Tools > Tilemaps > 8.");
            return;
        }
        var decoTiles = DecoNames.Select(n => Load<TileBase>("Deco/" + n)).ToArray();
        var spr = ImportSprites();

        Undo.SetCurrentGroupName("Niveau 8 : logo EPITECH");
        int undoGroup = Undo.GetCurrentGroup();

        var sol = Layer(grid, "Sol");
        var plat = Layer(grid, "Plateformes");
        var liq = Layer(grid, "Liquides");
        var deco = Layer(grid, "Deco");
        var inter = Layer(grid, "Interactifs");
        if (sol == null || plat == null || liq == null)
        {
            Debug.LogError("[Niveau 8] Il faut les calques Sol, Plateformes et Liquides dans la Grid (menus 2 et 5).");
            return;
        }
        if (deco == null) deco = plat;
        if (inter == null) inter = plat;

        var mine = new HashSet<Vector3Int>();
        foreach (var d in new[] { SolData, PlatData, LiqData, DecoData, OldData })
            foreach (var (p, _) in Decode(d)) mine.Add(p);
        foreach (var t in new[] { sol, plat, liq, deco })
        {
            var tm = t.GetComponent<Tilemap>();
            Undo.RegisterCompleteObjectUndo(tm, "Niveau 8");
            var cells = mine.Where(p => tm.HasTile(p)).ToArray();
            tm.SetTiles(cells, new TileBase[cells.Length]);
        }
        var inTm = inter.GetComponent<Tilemap>();
        Undo.RegisterCompleteObjectUndo(inTm, "Niveau 8");
        foreach (var c in OldButtons.Concat(Buttons.Select(b => new Vector2Int(b.x, b.y))))
        {
            var p = new Vector3Int(c.x, c.y, 0);
            if (inTm.GetTile(p) is ButtonTile) inTm.SetTile(p, null);
        }

        var occupied = new HashSet<Vector3Int>();
        foreach (var tm in grid.GetComponentsInChildren<Tilemap>(true))
        {
            if (tm.name.StartsWith(Prefix) || tm.name.Contains("_Depth_")) continue;
            tm.CompressBounds();
            foreach (var p in tm.cellBounds.allPositionsWithin)
                if (tm.HasTile(p)) occupied.Add(p);
        }

        int n = 0;
        n += Paint(sol, Decode(SolData), c => c == 'R' ? slopeR : c == 'G' ? slopeG : solTile, occupied);
        n += Paint(plat, Decode(PlatData), c => platTile, occupied);
        n += Paint(liq, Decode(LiqData), c => c == 'W' ? eau : lave, occupied);
        n += Paint(deco, Decode(DecoData), c => decoTiles[c - 'a'], occupied);

        foreach (Transform t in grid.transform.Cast<Transform>().ToList())
            if (t.name.StartsWith(Prefix)) Undo.DestroyObjectImmediate(t.gameObject);
        int groundLayer = LayerMask.NameToLayer("Ground");

        var groups = new Dictionary<string, Object>();
        var methods = new Dictionary<string, System.Func<string, UnityAction>>();
        foreach (var g in Groups)
        {
            bool full = g.mode == ActivablePlatforms.CollisionMode.Sol;
            var go = TileLayer(grid, g.name, Decode(g.cells).Select(e => e.Item1).ToArray(), full ? solTile : platTile, groundLayer,
                               full ? 1f : 0.42f, !full, full ? 1f : 0.8f, full ? 8 : 6);
            var ap = go.AddComponent<ActivablePlatforms>();
            ap.collisionMode = g.mode;
            ap.startState = g.start;
            ap.inactiveState = g.inactive;
            ap.stayActivated = g.stay;
            groups[g.name] = ap;
            methods[g.name] = m => m == "Activate" ? (UnityAction)ap.Activate : m == "Deactivate" ? (UnityAction)ap.Deactivate : (UnityAction)ap.Toggle;
        }
        TileLayer(grid, Prefix + "Plafond_Bas", Decode(LowCeilData).Select(e => e.Item1).ToArray(), solTile, groundLayer, 0.75f, false, 1f, 8);

        var root = new GameObject(Prefix + "Parcours");
        Undo.RegisterCreatedObjectUndo(root, "Parcours");
        root.transform.SetParent(grid.transform, false);

        var respawn = new GameObject("Respawn");
        respawn.transform.SetParent(root.transform, false);
        respawn.transform.position = SpawnPosition;
        var poison = BuildPoison(root.transform, spr, respawn.transform);
        methods["Poison"] = m => (UnityAction)poison.Descendre;
        foreach (var z in RiseZones)
        {
            var go = Zone(grid, root.transform, $"Montee du poison ({z.x0},{z.y0})", z.x0, z.x1, z.y0, z.y1);
            var rz = go.AddComponent<PoisonRiseZone>();
            rz.poison = poison;
            rz.niveauCible = z.target;
            rz.vitesse = z.speed;
        }

        foreach (var m in Movers)
        {
            var go = PlatformObject(grid, root.transform, m.name, m.x0, m.x1, m.y, spr, "mobile", groundLayer, out _);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            var mp = go.AddComponent<MovingPlatform>();
            mp.deplacement = new Vector3(m.dx, m.dy, 0f);
            mp.vitesse = m.speed;
            mp.pause = m.pause;
            methods[m.name] = a => a == "Activate" ? (UnityAction)mp.Activate : a == "Deactivate" ? (UnityAction)mp.Deactivate : (UnityAction)mp.Toggle;
        }

        int k = 0;
        foreach (var c in Crumbles)
        {
            var go = PlatformObject(grid, root.transform, $"Plateforme fragile {++k}", c.xMin, c.xMax - 1, c.yMin, spr, "crumble", groundLayer, out var visuel);
            go.AddComponent<CrumblingPlatform>().visuel = visuel;
        }

        var mat = new PhysicsMaterial("Caisse") { dynamicFriction = 0.15f, staticFriction = 0.15f, frictionCombine = PhysicsMaterialCombine.Minimum };
        k = 0;
        foreach (var c in Crates)
        {
            var go = new GameObject($"Caisse {++k}");
            go.transform.SetParent(root.transform, false);
            go.transform.position = grid.GetCellCenterWorld(new Vector3Int(c.x, c.y, 0)) + new Vector3(0f, -0.04f, 0f);
            if (groundLayer >= 0) go.layer = groundLayer;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr["caisse"];
            sr.sortingOrder = 1;
            go.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(1f, 1f, 1.6f);
            box.sharedMaterial = mat;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 20f;
            go.AddComponent<Crate>();
        }
        foreach (var w in Winds)
        {
            var go = Zone(grid, root.transform, w.name, w.x0, w.x1, w.y0, w.y1);
            go.layer = LayerMask.NameToLayer("Ignore Raycast");
            var ac = go.AddComponent<AirCurrent>();
            ac.direction = w.dir;
            ac.vitesse = w.speed;
            ac.trainee = spr["vent"];
            ac.nombreTrainees = Mathf.Clamp((w.x1 - w.x0 + 1) * (w.y1 - w.y0 + 1) / 8, 6, 60);
        }
        foreach (var b in Buttons)
        {
            var p = new Vector3Int(b.x, b.y, 0);
            if (occupied.Contains(p)) { Debug.LogWarning($"[Niveau 8] Case du bouton {p} déjà occupée, bouton ignoré."); continue; }
            inTm.SetTile(p, b.mode == TileButton.Mode.Verrou ? verrou : pression);
        }
        var it = inter.GetComponent<InteractiveTilemap>();
        if (it == null) it = Undo.AddComponent<InteractiveTilemap>(inter.gameObject);
        it.Sync();
        var byCell = inter.GetComponentsInChildren<TileButton>(true).ToDictionary(t => t.cell, t => t);
        foreach (var b in Buttons)
        {
            if (!byCell.TryGetValue(new Vector3Int(b.x, b.y, 0), out var btn)) continue;
            Undo.RecordObject(btn, "Bouton niveau 8");
            Undo.RecordObject(btn.gameObject, "Bouton niveau 8");
            btn.mode = b.mode;
            btn.activateur = b.act;
            btn.lesObjetsAppuient = b.objets;
            btn.cibles = b.cibles.Where(groups.ContainsKey).Select(c => (ActivablePlatforms)groups[c]).ToArray();
            Clear(btn.onPressed); Clear(btn.onReleased);
            Wire(btn.onPressed, b.press, methods);
            Wire(btn.onReleased, b.release, methods);
            btn.gameObject.name = $"{(b.mode == TileButton.Mode.Verrou ? "Bouton Verrou" : "Bouton Pression")} ({b.x},{b.y}) - {b.note}";
            EditorUtility.SetDirty(btn);
        }
        foreach (var lz in Object.FindObjectsByType<LiquidZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (lz.respawnPoint == null || lz.respawnPoint.name == "Respawn")
            {
                Undo.RecordObject(lz, "Respawn");
                lz.respawnPoint = respawn.transform;
                EditorUtility.SetDirty(lz);
            }
        k = 0;
        foreach (var c in Checkpoints)
        {
            var go = new GameObject($"Checkpoint {++k}");
            go.transform.SetParent(root.transform, false);
            go.transform.position = grid.GetCellCenterWorld(new Vector3Int(c.x, c.y, 0)) + new Vector3(0f, 0.5f, 0f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(3f, 4f, 2f);
            go.AddComponent<Checkpoint>().respawnPoint = respawn.transform;
        }
        var goal = Zone(grid, root.transform, "Arrivee", Goal.xMin, Goal.xMax - 1, Goal.yMin, Goal.yMax - 1);
        goal.AddComponent<LevelGoal>();

        SetPlayer("Player 1", "Fire");
        SetPlayer("Player 2", "Water");

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(grid.gameObject.scene);
        Selection.activeGameObject = root;
        Debug.Log($"[Niveau 8] Logo EPITECH construit : {n} cases, {Groups.Length} calques activables, {Buttons.Length} boutons, {Movers.Length} plateformes mobiles, {Crumbles.Length} plateformes fragiles, {Winds.Length} courants d'air.");
    }

    [MenuItem("Tools/Tilemaps/Niveau 8/Effacer le logo généré")]
    public static void Erase()
    {
        var grid = FindGrid();
        if (grid == null) return;
        if (!EditorUtility.DisplayDialog("Niveau 8", "Effacer tout ce que le menu « Construire le logo EPITECH » a créé (le haut du E fait à la main est gardé) ?", "Effacer", "Annuler"))
            return;
        Undo.SetCurrentGroupName("Effacer niveau 8");
        int undoGroup = Undo.GetCurrentGroup();
        var mine = new HashSet<Vector3Int>();
        foreach (var d in new[] { SolData, PlatData, LiqData, DecoData, OldData })
            foreach (var (p, _) in Decode(d)) mine.Add(p);
        foreach (var name in new[] { "Sol", "Plateformes", "Liquides", "Deco" })
        {
            var t = Layer(grid, name);
            if (t == null) continue;
            var tm = t.GetComponent<Tilemap>();
            Undo.RegisterCompleteObjectUndo(tm, "Effacer");
            var cells = mine.Where(p => tm.HasTile(p)).ToArray();
            tm.SetTiles(cells, new TileBase[cells.Length]);
        }
        var inter = Layer(grid, "Interactifs");
        if (inter != null)
        {
            var tm = inter.GetComponent<Tilemap>();
            Undo.RegisterCompleteObjectUndo(tm, "Effacer");
            foreach (var c in OldButtons.Concat(Buttons.Select(b => new Vector2Int(b.x, b.y))))
            {
                var p = new Vector3Int(c.x, c.y, 0);
                if (tm.GetTile(p) is ButtonTile) tm.SetTile(p, null);
            }
            var it = inter.GetComponent<InteractiveTilemap>();
            if (it != null) it.Sync();
        }
        foreach (Transform t in grid.transform.Cast<Transform>().ToList())
            if (t.name.StartsWith(Prefix)) Undo.DestroyObjectImmediate(t.gameObject);
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(grid.gameObject.scene);
    }

    static Grid FindGrid()
    {
        var all = Object.FindObjectsByType<Grid>(FindObjectsSortMode.None);
        return all.FirstOrDefault(g => g.name == "Level Grid") ?? all.FirstOrDefault();
    }

    static Transform Layer(Grid grid, string name) => grid.transform.Find(name);

    static T Load<T>(string name) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"{TilesDir}/{name}.asset");

    static Dictionary<string, Sprite> ImportSprites()
    {
        var res = new Dictionary<string, Sprite>();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpritesDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            bool tiled = name.StartsWith("poison");
            int ppu = name == "vent" ? 128 : 256;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            bool dirty = imp.textureType != TextureImporterType.Sprite || imp.spritePixelsPerUnit != ppu
                         || settings.spriteMeshType != SpriteMeshType.FullRect || imp.textureCompression != TextureImporterCompression.Uncompressed;
            if (dirty)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                imp.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                imp.SetTextureSettings(settings);
                imp.SaveAndReimport();
            }
            res[name] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        foreach (var need in new[] { "caisse", "vent", "poison_surface", "poison_fond", "mobile_single", "crumble_single" })
            if (!res.ContainsKey(need) || res[need] == null)
                Debug.LogError($"[Niveau 8] Sprite {need} introuvable dans {SpritesDir}.");
        return res;
    }

    static GameObject TileLayer(Grid grid, string name, Vector3Int[] cells, TileBase tile, int layer, float heightFraction, bool oneWay, float thickness, int slices)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(grid.transform, false);
        if (layer >= 0) go.layer = layer;
        var r = go.GetComponent<TilemapRenderer>();
        r.sortingOrder = -1;
        r.mode = TilemapRenderer.Mode.Chunk;
        go.GetComponent<Tilemap>().SetTiles(cells, Enumerable.Repeat(tile, cells.Length).ToArray());
        var col = go.AddComponent<TilemapCollider3D>();
        col.oneWay = oneWay;
        col.heightFraction = heightFraction;
        var depth = go.AddComponent<TilemapDepth>();
        depth.thickness = thickness;
        depth.slices = slices;
        return go;
    }

    static GameObject PlatformObject(Grid grid, Transform parent, string name, int x0, int x1, int y, Dictionary<string, Sprite> spr, string kind, int layer, out Transform visuel)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Vector3 c0 = grid.GetCellCenterWorld(new Vector3Int(x0, y, 0));
        Vector3 c1 = grid.GetCellCenterWorld(new Vector3Int(x1, y, 0));
        go.transform.position = (c0 + c1) * 0.5f;
        if (layer >= 0) go.layer = layer;
        visuel = new GameObject("Visuel").transform;
        visuel.SetParent(go.transform, false);
        for (int x = x0; x <= x1; x++)
        {
            string part = x0 == x1 ? "single" : x == x0 ? "left" : x == x1 ? "right" : "mid";
            var s = new GameObject($"{part} {x}");
            s.transform.SetParent(visuel, false);
            s.transform.position = grid.GetCellCenterWorld(new Vector3Int(x, y, 0));
            var sr = s.AddComponent<SpriteRenderer>();
            sr.sprite = spr.TryGetValue($"{kind}_{part}", out var sp) ? sp : null;
            sr.sortingOrder = 0;
        }
        var box = go.AddComponent<BoxCollider>();
        float w = x1 - x0 + 1;
        box.size = new Vector3(w, 0.42f, 2f);
        box.center = new Vector3(0f, 0.5f - 0.21f, 0f);
        return go;
    }

    static GameObject Zone(Grid grid, Transform parent, string name, int x0, int x1, int y0, int y1)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Vector3 a = grid.CellToWorld(new Vector3Int(x0, y0, 0));
        Vector3 b = grid.CellToWorld(new Vector3Int(x1 + 1, y1 + 1, 0));
        go.transform.position = (a + b) * 0.5f;
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(b.x - a.x, b.y - a.y, 2f);
        return go;
    }

    static PoisonFlood BuildPoison(Transform parent, Dictionary<string, Sprite> spr, Transform respawn)
    {
        var go = new GameObject("Poison");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(225f, 0f, 0.05f);
        var pf = go.AddComponent<PoisonFlood>();
        pf.niveau = PoisonStart;
        pf.respawnPoint = respawn;
        const float width = 620f;
        SpriteRenderer Make(string n, Sprite s, float scale, float height, int order)
        {
            var c = new GameObject(n);
            c.transform.SetParent(go.transform, false);
            c.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = c.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(width / scale, height / scale);
            sr.sortingOrder = order;
            sr.color = new Color(1f, 1f, 1f, 0.93f);
            return sr;
        }
        pf.surface = Make("Surface", spr["poison_surface"], 2f, 2f, -3);
        pf.corps = Make("Corps", spr["poison_fond"], 4f, 200f, -3);
        pf.hautLiquideDansSurface = 0.83f;
        AddPears(pf);
        return pf;
    }

    const float PearPPU = 120f;

    static Sprite PearSprite()
    {
        var guids = AssetDatabase.FindAssets("pngtree-fresh-pear t:Texture2D");
        if (guids.Length == 0) guids = AssetDatabase.FindAssets("pear t:Texture2D");
        if (guids.Length == 0) { Debug.LogWarning("[Niveau 8] Texture de poire (pngtree...) introuvable : poison laissé sans poires."); return null; }
        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        var settings = new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        if (imp.textureType != TextureImporterType.Sprite || imp.spritePixelsPerUnit != PearPPU
            || settings.spriteMeshType != SpriteMeshType.FullRect || imp.wrapMode != TextureWrapMode.Repeat)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = PearPPU;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void AddPears(PoisonFlood pf)
    {
        if (pf == null || pf.corps == null) return;
        var old = pf.corps.transform.Find("Poires");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var pear = PearSprite();
        if (pear == null) return;
        var c = pf.corps;
        Vector2 world = new Vector2(c.size.x * c.transform.lossyScale.x, c.size.y * c.transform.lossyScale.y);
        var go = new GameObject("Poires");
        go.transform.SetParent(c.transform, false);
        float inv = 1f / c.transform.lossyScale.x;
        go.transform.localScale = new Vector3(inv, 1f / c.transform.lossyScale.y, 1f);
        go.transform.localPosition = new Vector3(0f, 0f, -0.01f * inv);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = pear;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = world;
        sr.sortingLayerID = c.sortingLayerID;
        sr.sortingOrder = c.sortingOrder;
        sr.color = Color.white;
    }

    [MenuItem("Tools/Tilemaps/Niveau 8/Mettre des poires dans le poison")]
    static void PearsMenu()
    {
        var pf = Object.FindFirstObjectByType<PoisonFlood>();
        if (pf == null) { Debug.LogWarning("[Niveau 8] Aucun PoisonFlood dans la scène : construis d'abord le niveau 8."); return; }
        AddPears(pf);
        EditorSceneManager.MarkSceneDirty(pf.gameObject.scene);
        Debug.Log("[Niveau 8] Poison rempli de poires.");
    }

    static void SetPlayer(string name, string tag)
    {
        var go = GameObject.Find(name);
        if (go == null) { Debug.LogWarning($"[Niveau 8] {name} introuvable : mets-lui le tag {tag} à la main."); return; }
        Undo.RecordObject(go, "Tag joueur");
        try { go.tag = tag; } catch (UnityException) { Debug.LogWarning($"[Niveau 8] Le tag {tag} n'existe pas."); }
        int pl = LayerMask.NameToLayer("Player");
        if (pl >= 0) go.layer = pl;
        EditorUtility.SetDirty(go);
    }

    static int Paint(Transform layer, List<(Vector3Int, char)> cells, System.Func<char, TileBase> tileFor, HashSet<Vector3Int> occupied)
    {
        var tm = layer.GetComponent<Tilemap>();
        Undo.RegisterCompleteObjectUndo(tm, "Niveau 8");
        var ps = new List<Vector3Int>(); var ts = new List<TileBase>();
        foreach (var (p, c) in cells)
        {
            if (occupied.Contains(p)) continue;
            var t = tileFor(c);
            if (t == null) continue;
            ps.Add(p); ts.Add(t);
        }
        tm.SetTiles(ps.ToArray(), ts.ToArray());
        return ps.Count;
    }

    static List<(Vector3Int, char)> Decode(string data)
    {
        var list = new List<(Vector3Int, char)>();
        foreach (var row in data.Split('|'))
        {
            int colon = row.IndexOf(':');
            if (colon < 0) continue;
            int y = int.Parse(row.Substring(0, colon));
            foreach (var run in row.Substring(colon + 1).Split(' '))
            {
                var f = run.Split(',');
                if (f.Length < 3) continue;
                int x = int.Parse(f[0]), n = int.Parse(f[1]);
                char c = f[2][0];
                for (int i = 0; i < n; i++) list.Add((new Vector3Int(x + i, y, 0), c));
            }
        }
        return list;
    }

    static void Clear(UnityEventBase e)
    {
        for (int i = e.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(e, i);
    }

    static void Wire(UnityEvent e, string[] actions, Dictionary<string, System.Func<string, UnityAction>> methods)
    {
        foreach (var a in actions)
        {
            int dot = a.LastIndexOf('.');
            if (!methods.TryGetValue(a.Substring(0, dot), out var f)) { Debug.LogWarning($"[Niveau 8] Action inconnue {a}"); continue; }
            UnityEventTools.AddVoidPersistentListener(e, f(a.Substring(dot + 1)));
        }
    }
}
