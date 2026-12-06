using System;
using System.Collections.Generic;
using UnityEngine;

// 뽑기에 나오는 유닛 목록과 등급별 확률을 담는 데이터 파일.
// grades 목록 순서 = 등급 순서 (0번이 제일 낮은 등급). 합성하면 다음 번호 등급이 나온다.
[CreateAssetMenu(fileName = "UnitDatabase", menuName = "TowerDefense/Unit Database")]
public class UnitDatabase : ScriptableObject
{
    public List<UnitGrade> grades = new List<UnitGrade>();

    public int GradeCount => grades.Count;

    // 이 등급이 뽑기로 나올 수 있는지 (확률 0이면 합성으로만 얻는다)
    public bool CanDraw(int grade)
    {
        return grades[grade].units.Count > 0 && grades[grade].weight > 0f;
    }

    // 확률(가중치)에 따라 등급을 하나 고른다. 뽑기로 안 나오는 등급은 건너뛴다.
    public int RollGrade()
    {
        float total = 0f;
        for (int i = 0; i < grades.Count; i++)
            if (CanDraw(i)) total += grades[i].weight;

        float roll = UnityEngine.Random.Range(0f, total);
        int last = 0;
        for (int i = 0; i < grades.Count; i++)
        {
            if (!CanDraw(i)) continue;
            last = i;
            roll -= grades[i].weight;
            if (roll < 0f) return i;
        }
        return last;   // roll이 정확히 total일 때
    }

    // 해당 등급에서 유닛 하나를 무작위로 고른다
    public Tower RandomUnit(int grade)
    {
        List<Tower> list = grades[grade].units;
        if (list.Count == 0) return null;
        return list[UnityEngine.Random.Range(0, list.Count)];
    }

    // 화면에 보여줄 확률(%) 계산
    public float ChancePercent(int grade)
    {
        float total = 0f;
        for (int i = 0; i < grades.Count; i++)
            if (CanDraw(i)) total += grades[i].weight;
        if (total <= 0f || !CanDraw(grade)) return 0f;
        return grades[grade].weight / total * 100f;
    }
}

[Serializable]
public class UnitGrade
{
    public string gradeName = "일반";
    public Color color = Color.gray;   // 유닛 테두리 색
    public float weight = 70f;          // 뽑힐 확률 비중 (다른 등급과 비교한 상대값)
    public int sellPrice = 15;          // 이 등급 유닛을 팔 때 돌려받는 골드
    public int upgradeCost = 20;        // 이 등급 강화 첫 가격
    public int upgradeCostIncrease = 10;   // 강화할 때마다 오르는 가격
    public List<Tower> units = new List<Tower>();
}
