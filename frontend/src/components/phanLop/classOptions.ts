import type { OpenClass } from '../../types';

/** Lớp có đặt khoảng điểm đầu vào và điểm của học sinh nằm trong khoảng đó */
export function isScoreFit(cls: OpenClass, score?: number | null): boolean {
  if (score === null || score === undefined) return false;
  const { entranceFrom: from, entranceTo: to } = cls;
  if (from === null && to === null) return false;
  return (from === null || score >= from) && (to === null || score <= to);
}

/** Danh sách lớp cho ô chọn: lớp hợp điểm đưa lên đầu, chỉ là gợi ý nên vẫn chọn được lớp khác */
export function buildClassOptions(
  classes: OpenClass[],
  score?: number | null,
  showCatchUpNote = true, // Chuyển lớp thì không phải học đuổi nên không cần ghi
) {
  const fit = classes.filter((c) => isScoreFit(c, score));
  const others = classes.filter((c) => !isScoreFit(c, score));
  return [...fit, ...others].map((cls) => {
    const notes = [
      isScoreFit(cls, score) ? ' · hợp điểm' : '',
      showCatchUpNote && cls.mustCatchUp ? ' · >2 tuần' : '',
      cls.remainingSlots <= 0 ? ' [ĐỦ]' : '',
    ].join('');
    return {
      value: cls.id,
      label: `${cls.classCode} (còn ${Math.max(0, cls.remainingSlots)})${notes}`,
    };
  });
}
