using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewSong", menuName = "MelodyFarm/Song Data")]
public class SongData : ScriptableObject
{
    public string songName;
    [Tooltip("Chuỗi các nốt cần đánh. 0:Do, 1:Re, 2:Mi, 3:Fa, 4:Sol, 5:La, 6:Si")]
    public List<int> noteSequence; 
}