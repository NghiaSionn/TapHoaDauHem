# Game Concept: Tạp Hóa Đầu Hẻm

*Created: 2026-12-07*
*Status: Draft*

---

## Elevator Pitch

> Một game mô phỏng tạp hóa thư giãn trên mobile, nơi bạn bày hàng, tiếp khách
> xóm và tự tay trang trí tiệm đầu hẻm theo gu riêng, trong một con hẻm Việt
> bằng đất sét biết để ý cách bạn bày.

---

## Core Identity

| Aspect | Detail |
| ---- | ---- |
| **Genre** | Mô phỏng quản lý cửa hàng (shop sim / tycoon) + trang trí (cozy decorating) |
| **Platform** | Mobile — Android trước (MVP), iOS sau MVP |
| **Target Audience** | Người chơi Việt Nam thích sáng tạo và thư giãn (xem Target Player Profile) |
| **Player Count** | Một người chơi |
| **Session Length** | 10–30 phút (mỗi ngày trong game 3–5 phút) |
| **Monetization** | Chưa quyết |
| **Estimated Scope** | Medium (6–9 tháng, solo) cho bản đầy đủ; MVP 4–6 tuần |
| **Comparable Titles** | Các tycoon cửa hàng trên Roblox (vd. Retail Tycoon 2), game quản lý cửa hàng cozy trên mobile (vd. Good Pizza, Great Pizza). Doanh số/người chơi: not researched |

---

## Core Fantasy

"Góc nhỏ ấm áp của riêng mình trong xóm, xây theo cách của mình."

Bạn bắt đầu với một sạp tạp hóa trống trơn ở đầu hẻm và tự tay biến nó thành
cái tiệm mang đậm gu của bạn. Không ai bắt bạn bày "đúng", không ai phạt bạn
vì bày "xấu"; bạn bày, bạn bán, rồi ngồi ngắm thành quả trong nắng chiều 4 giờ,
trong khi bà hàng xóm ghé qua khen chậu cây mới.

Lý do chọn game này thay vì thứ khác: nó là chỗ để thư giãn và tự thể hiện,
không áp lực, trong một khung cảnh quen thuộc với người Việt mà hiếm game nào làm.

---

## Unique Hook

"Giống một game quản lý cửa hàng cozy, **và còn là** một con hẻm Việt biết để ý
cách bạn trang trí."

- Khách quen trong xóm bình luận về đồ trang trí bạn đặt; màn tổng kết cuối ngày
  có ảnh "Tiệm hôm nay".
- Không khí xóm Việt (gạch bông, mái tôn, ghế nhựa, cửa cuốn, hàng hóa quen thuộc)
  là bối cảnh hiếm trong thể loại.
- Vài vị khách bựa hiếm hoi mang tới những màn hài nhẹ nhàng, không bao giờ gây mất mát.

Hook ảnh hưởng gameplay: việc trang trí được game "nhìn thấy" và phản hồi, nên
trang trí trở thành phần thưởng có ý nghĩa dù không tăng chỉ số.

*Lựa chọn khác đã cân nhắc:* "Mở Cửa 24/7" (sưu tầm khách quái dị) — chất liệu
clip mạnh nhưng tốn nội dung; "Tiệm Của Tui" (trang trí thuần) — nét riêng yếu.
Concept hiện tại là nền của "Tạp Hóa Đầu Hẻm" cộng 3–5 khách bựa từ "Mở Cửa 24/7".

---

## Player Experience Analysis (MDA Framework)

### Target Aesthetics (What the player FEELS)

| Aesthetic | Priority | How We Deliver It |
| ---- | ---- | ---- |
| **Expression** (self-expression, creativity) | 1 | Đặt đồ trang trí tự do, chọn hàng bán, tiệm mang gu riêng; game phản hồi bằng bình luận khách và ảnh "Tiệm hôm nay" |
| **Submission** (relaxation, comfort zone) | 2 | Không thua, không đếm ngược gắt, ngày ngắn có điểm dừng, âm thanh ASMR |
| **Sensation** (sensory pleasure) | 3 | Âm thanh êm (lon chạm kệ, gói snack sột soạt, "ting" máy tính tiền), hình đất sét mềm, nắng chiều |
| **Fantasy** (make-believe, role-playing) | 4 | Làm chủ tiệm tạp hóa đầu hẻm, quen với cả xóm |
| **Discovery** (exploration, secrets) | 5 | Gặp các vị khách bựa, mở khóa hàng và đồ trang trí mới |
| **Narrative** (drama, story arc) | 6 | Mạch nhẹ: từ sạp nhỏ lên tiệm tạp hóa; khách quen có cá tính |
| **Challenge** (obstacle course, mastery) | N/A | Cố ý không có — xung đột với trụ cột Chill |
| **Fellowship** (social connection) | N/A | Không chơi mạng ở bản đầu |

### Key Dynamics (Emergent player behaviors)

- Người chơi dừng lại để sắp xếp lại tiệm chỉ vì muốn nó đẹp hơn, không vì hiệu quả.
- Người chơi chụp/khoe ảnh "Tiệm hôm nay" hoặc quay clip khoảnh khắc khách bựa, hàng đổ.
- Người chơi "thêm một ngày nữa" để đủ tiền mua món trang trí đang thèm.
- Người chơi thử các loại hàng/trang trí khác nhau để xem khách quen nói gì.

### Core Mechanics (Systems we build)

1. **Bán hàng:** khách vào, lấy hàng trên kệ, ra quầy; chạm để tính tiền với phản hồi ASMR.
2. **Kho và bày hàng:** kệ vơi dần, người chơi bổ sung; mua hàng giữa các ngày.
3. **Chu kỳ ngày:** ngày 3–5 phút, cuối ngày tổng kết (tiền, khách vui, ảnh "Tiệm hôm nay").
4. **Trang trí:** chế độ trang trí riêng giữa các ngày; đặt đồ (MVP: vị trí cố định; sau: lưới tự do), chỉ để đẹp.
5. **Tiến triển tiệm:** 2 bậc (sạp đầu hẻm → tiệm tạp hóa), giữ nguyên bố cục khi lên bậc.

---

## Player Motivation Profile

### Primary Psychological Needs Served

| Need | How This Game Satisfies It | Strength |
| ---- | ---- | ---- |
| **Autonomy** (freedom, meaningful choice) | Trang trí tự do, tự chọn bán gì và mua gì, không có cách bày "đúng" | Core |
| **Competence** (mastery, skill growth) | Tiệm lớn dần, tiền tăng, kệ gọn đẹp, mở khóa bậc tiệm | Supporting |
| **Relatedness** (connection, belonging) | Khách quen trong xóm nhận ra và bình luận về tiệm; khách bựa có cá tính | Supporting |

### Player Type Appeal (Bartle Taxonomy)

- [x] **Achievers** (goal completion, collection, progression) — How: mở khóa đồ trang trí, hàng hóa, bậc tiệm; gặp đủ khách bựa
- [x] **Explorers** (discovery, understanding systems, finding secrets) — How: khám phá phản ứng của khách với các kiểu trang trí, khách bựa hiếm
- [ ] **Socializers** (relationships, cooperation, community) — How: chỉ gián tiếp qua chia sẻ ảnh/clip bên ngoài game
- [ ] **Killers/Competitors** (domination, PvP, leaderboards) — How: không phục vụ (anti-pillar)

Theo Quantic Foundry: người chơi chính là **Creative (Design)** và **Immersion/Fantasy**;
phụ là **Completion** (sưu tầm). Không dành cho người thích cạnh tranh, xếp hạng,
hay tối ưu lợi nhuận gắt gao.

### Flow State Design

- **Onboarding curve**: 10 phút đầu: ngày 1 hướng dẫn bày hàng và tính tiền với
  2–3 khách; cuối ngày 1 mở chế độ trang trí với 1 món miễn phí. Không có màn chữ dài.
- **Difficulty scaling**: Không tăng độ khó theo nghĩa thử thách; thay vào đó tăng
  *sự phong phú*: thêm loại hàng, thêm khách mỗi ngày, thêm đồ trang trí, bậc tiệm mới.
- **Feedback clarity**: Tiền cuối ngày, khách vui (biểu cảm), bình luận khách quen,
  ảnh "Tiệm hôm nay" so với ngày trước.
- **Recovery from failure**: Không có thất bại. Khách chờ lâu thì thong thả đi ra,
  không mất tiền; hàng đổ không mất hàng.

---

## Core Loop

### Moment-to-Moment (30 seconds)

Một lượt khách: khách bước vào, lựa hàng trên kệ, ra quầy; người chơi chạm để tính
tiền — tiếng "ting", đồng xu rơi lách cách. Hành động tự nó thỏa mãn nhờ phản hồi
âm thanh và hình ảnh mềm mại kiểu ASMR. Độ sâu nhẹ: kệ vơi dần, người chơi bày lại.

### Short-Term (5-15 minutes)

Một ngày bán hàng (3–5 phút): sáng mở cửa với kệ đầy, khách đến đều, bổ sung hàng,
thỉnh thoảng (từ v0.2) một vị khách bựa. Cuối ngày đóng cửa và tổng kết. "Thêm một
ngày nữa" nằm ở màn tổng kết: thấy mình sắp đủ tiền cho món trang trí đang thèm.

### Session-Level (30-120 minutes)

Trên mobile, buổi chơi điển hình 10–30 phút: vài ngày liên tiếp, xen giữa là mua hàng
và trang trí. Điểm dừng tự nhiên sau mỗi màn tổng kết. Lý do quay lại: món đồ sắp mua
được, khách bựa chưa gặp, bậc tiệm sắp mở.

### Long-Term Progression

Sạp đầu hẻm → tiệm tạp hóa (2 bậc). Mỗi bậc mở thêm diện tích, kệ, loại hàng, đồ
trang trí; bố cục cũ được giữ. Mục tiêu dài hạn: một cái tiệm hoàn chỉnh theo phong
cách riêng. "Xong" khi đạt bậc cao nhất, nhưng vẫn trang trí tiếp được. Thuê nhân
viên và bậc cửa hàng hiện đại: bản sau.

### Retention Hooks

- **Curiosity**: khách bựa chưa gặp, đồ trang trí và hàng hóa chưa mở khóa.
- **Investment**: cái tiệm mình đã bỏ công trang trí (được lưu lại).
- **Social**: chia sẻ ảnh "Tiệm hôm nay" và clip khoảnh khắc bựa (bên ngoài game).
- **Mastery**: nhẹ — bày kệ gọn đẹp hơn, nhưng không có xếp hạng.

---

## Game Pillars

### Pillar 1: Chill như ASMR

Không có áp lực trừng phạt: mọi âm thanh, hiệu ứng và hệ thống đều mềm.

*Design test*: Khách chờ lâu ở quầy — họ bỏ đi giận dữ và mất doanh thu, hay vui vẻ
chờ tiếp / thong thả đi ra không bị phạt? Trụ cột này chọn **vui vẻ, không bị phạt**.

### Pillar 2: Tiệm của tui, gu của tui

Người chơi tự quyết định cửa hàng trông thế nào, và game nhận ra điều đó (khách quen
bình luận về trang trí; ảnh "Tiệm hôm nay" cuối ngày). Đồ trang trí chỉ để đẹp, không
tăng chỉ số. Lên bậc tiệm giữ nguyên đồ và bố cục.

*Design test*: Phân vân giữa bố cục hiệu quả cố định và đặt tự do → chọn **tự do**,
kể cả khi kém hiệu quả.

### Pillar 3: Bựa mà dễ thương

Khi khách bựa gây rắc rối, kết quả là tiếng cười, không bao giờ là mất mát. Khách
bựa hiếm (3–5 vị). Hàng đổ không mất hàng. Không đùa chế giễu một nhóm người (vùng
miền, giọng nói, tầng lớp).

*Design test*: Thằng nhóc trộm kẹo — rượt đuổi/phạt, hay nhún vai cười cho qua? →
**nhún vai cười cho qua**.

### Pillar 4: Hơi thở xóm Việt

Làm cho người Việt trước: hàng hóa, biển hiệu, câu thoại, trò đùa đậm chất Việt.
Tiệm có 2 bậc (sạp đầu hẻm → tiệm tạp hóa), không có bậc cửa hàng tiện lợi vô hồn.

*Design test*: Món quen với người Việt hay món dễ hiểu với người nước ngoài → chọn
**quen với người Việt**.

### Quy tắc về tiền

Tiền để mua sự thể hiện bản thân (hàng mới, đồ trang trí, nâng bậc), không bao giờ
để phán xét bạn.

### Cách xử lý giằng co giữa các trụ cột

- **Chill vs Xóm Việt:** hẻm thật thì ồn — tiếng xe, tiếng rao được lọc thành âm nền êm.
- **Chill vs Bựa:** hàng đổ là khoảnh khắc đặc trưng — hỗn loạn mà mềm, lộp độp, lăn lóc,
  không đổ vỡ gắt.
- **Tiệm của tui vs nâng bậc:** lên bậc giữ nguyên bố cục.
- **Xóm Việt vs cửa hàng hiện đại:** bỏ bậc hiện đại khỏi phạm vi hiện tại.

### Anti-Pillars (What This Game Is NOT)

- **NOT thua cuộc / phá sản**: phá Chill như ASMR.
- **NOT đếm ngược hay chạy đua thời gian gắt**: phá Chill như ASMR (ngày 3–5 phút chỉ là nhịp, không phải áp lực).
- **NOT ép bố cục "đúng" hay phạt trang trí xấu**: phá Tiệm của tui, gu của tui.
- **NOT chơi mạng / PvP ở bản đầu**: vỡ phạm vi và tạo áp lực so sánh.
- **NOT hài thô tục hay chế giễu**: phá Bựa mà dễ thương.
- **NOT thuê nhân viên trong bản đầu**: không phục vụ trụ cột nào, chỉ giảm thao tác cốt lõi; dời sang bản sau.

*Review:* CD-PILLARS trả về CONCERNS; các điều chỉnh yêu cầu (mở rộng Pillar 1 sang
hệ thống, phản hồi trang trí cụ thể, phép thử theo hậu quả cho Pillar 3, quyết định
bậc tiệm và đối tượng cho Pillar 4, quy tắc về tiền) đã được áp dụng ở trên.

---

## Visual Identity Anchor

**Hướng: "Hẻm Đất Sét" (Clay Alley Diorama)** — AD-CONCEPT-VISUAL: STRONG, người dùng chọn.

**Quy tắc hình ảnh:** *Mọi thứ trong hẻm trông như bóp được: không góc nhọn, không bóng gắt.*

**Nguyên tắc hỗ trợ:**

1. **Đồ chơi đất sét của con hẻm thật.** Mô hình nhìn từ camera 3/4 cố định, nắng chiều 4 giờ
   ấm và xiên. *Phép thử:* phân vân giữa chi tiết chân thực và hình khối mềm đơn giản → chọn
   **hình khối mềm**.
2. **Nhân vật tròn, thấp, nặng phía dưới** (dáng quả lê / bánh bao, ~2.5 đầu), tay kiểu găng,
   mắt chấm — khác hẳn kiểu chibi đầu to. Không sao chép tỉ lệ, trang phục hay giao diện của
   game tham khảo. *Phép thử:* phân vân giữa giống phong cách game X và dáng riêng → **dáng riêng**.
3. **Chuyển động squash & stretch.** Hàng đổ thì lắc lư, bẹp khi chạm đất, không bao giờ vỡ.
   *Phép thử:* phân vân giữa hiệu ứng vỡ tan và nảy bẹp → **nảy bẹp**.

**Triết lý màu sắc:**
- Một ảnh màu chung (palette atlas) cho mọi model; màu phẳng/vertex, không texture riêng.
- Màu từ hẻm thật: tường vàng vôi, cửa sắt/song cửa xanh ngọc phai, gạch bông và đất nung,
  mái tôn xanh, hoa giấy hồng làm điểm nhấn.
- **Thế giới màu dịu, ấm; hàng hóa và thứ tương tác được thì màu tươi** (mượn từ hướng
  "Bao Bì Rực Rỡ").
- Cuối ngày ánh sáng chuyển cam hoàng hôn rồi tím đèn lồng — thời gian trong ngày nói bằng màu,
  không cần giao diện.
- Đồ trang trí lấy màu từ bảng màu chọn sẵn (không chọn RGB tự do) để tiệm luôn hài hòa
  *(provisional — khuyến nghị của art-director, chốt ở /art-bible)*.
- Chữ viết tay kiểu "Sổ Tay Xóm" chỉ dùng cho giao diện và biển hiệu *(provisional)*.
- Không dùng bao bì thương hiệu thật; hàng hóa là bản nhại nguyên bản.

---

## Inspiration and References

| Reference | What We Take From It | What We Do Differently | Why It Matters |
| ---- | ---- | ---- | ---- |
| Tycoon cửa hàng trên Roblox / Retail Tycoon 2 | Vòng kiếm tiền → nâng cấp → mở rộng; tự làm trước rồi tự động hóa | Trọng tâm là thể hiện và thư giãn, không tối ưu lợi nhuận; bối cảnh xóm Việt | Người dùng đã chơi và thích thể loại; xác nhận vòng tiến triển hấp dẫn |
| Good Pizza, Great Pizza | Shop sim cozy trên mobile, khách có cá tính, nhịp ngày | Trang trí tự do được game phản hồi; 3D đất sét; không khí Việt | Cho thấy shop sim nhẹ nhàng hợp mobile |
| Game xã hội mobile low-poly chibi (vd. Play Together) | Cảm giác 3D low-poly dễ thương, màu tươi | Dáng nhân vật riêng (quả lê/bánh bao), không sao chép tỉ lệ, trang phục, UI | Tham chiếu phong cách người dùng nêu |

**Non-game inspirations**: Tiệm tạp hóa đầu hẻm ở Việt Nam (ghế nhựa, cửa cuốn, gạch bông,
mái tôn, dây điện chằng chịt, hoa giấy); video ASMR (sắp xếp đồ, âm thanh êm); mô hình đất
sét / đồ chơi vinyl.

---

## Target Player Profile

| Attribute | Detail |
| ---- | ---- |
| **Age range** | 13–30 *(guessed)* |
| **Gaming experience** | Casual đến mid-core |
| **Time availability** | 10–30 phút mỗi lần, trên điện thoại, sau giờ học/giờ làm |
| **Platform preference** | Mobile (Android trước) |
| **Current games they play** | Tycoon trên Roblox, game quản lý/trang trí cozy trên mobile, và cả game thi đấu (LMHT, Valorant, CS) khi cần thứ ngược lại để thư giãn |
| **What they're looking for** | Một chỗ thư giãn để tự sáng tạo, trong bối cảnh quen thuộc của người Việt |
| **What would turn them away** | Áp lực thời gian, bị phạt/thua, quảng cáo hoặc pay-to-win dồn dập, hài thô tục |

---

## Technical Considerations

| Consideration | Assessment |
| ---- | ---- |
| **Recommended Engine** | Unity (người dùng chọn; TD-FEASIBILITY: Unity hợp lý cho 3D mobile, nhiều tài liệu và asset). Phiên bản chưa ghim — `/setup-engine` |
| **Key Technical Challenges** | Đặt đồ bằng cảm ứng; khách tìm đường trong bố cục do người chơi tạo; lưu/tải bố cục; hiệu năng và pin mobile; lần đầu dùng Unity và build mobile |
| **Art Style** | 3D stylized low-poly "đất sét" |
| **Art Pipeline Complexity** | Low–Medium: một palette atlas, màu phẳng; asset pack CC0 tô lại; MVP dùng khách "cục đất sét" hoạt ảnh bằng code, không rig xương |
| **Audio Needs** | Moderate — âm thanh ASMR là trụ cột, cần tinh chỉnh nhiều; có thể dùng gói âm thanh có giấy phép |
| **Networking** | None |
| **Content Volume** | MVP: 4 hàng, 4 đồ trang trí, 1 tiệm. Đầy đủ: 1 hẻm, 2 bậc tiệm, ~20–25 hàng, ~30–40 đồ trang trí, 3–5 khách bựa |
| **Procedural Systems** | Không; chỉ biến thể màu/phụ kiện cho khách thường |

**Hướng kỹ thuật từ TD-FEASIBILITY (provisional, chốt bằng ADR):**
- Chế độ "Trang trí" riêng giữa các ngày; kéo bóng mờ nổi trên ngón tay, ô xanh/đỏ, xoay 90° bằng nút, có hoàn tác.
- Đặt đồ trên lưới kèm **kiểm tra lối đi** (flood fill từ cửa): không cho đặt nếu chặn quầy hoặc kệ. Đáng làm ADR đầu tiên.
- Tìm đường bằng grid A*/BFS trên chính lưới đặt đồ (thay vì NavMesh).
- Hàng đổ bằng **hoạt ảnh giả lập** (người dùng chọn), không vật lý thật.
- Lưu JSON có số phiên bản định dạng; lưu cuối ngày và khi app vào nền.
- URP mobile, khóa 30 fps, 1 đèn, bóng đơn giản, không post-processing.
- Ngân sách: < 150 draw call, < 100k tam giác trên màn hình, < 8–10 khách hoạt ảnh cùng lúc, 33 ms/khung trên Android tầm trung (~2021+).
- Build Android lên máy thật ngay tuần 1.

---

## Risks and Open Questions

### Design Risks

- Không có thua cuộc nên vòng chơi có thể nhạt và lặp sau vài ngày.
- Trang trí chỉ để đẹp: nếu phản hồi của game (bình luận khách, ảnh "Tiệm hôm nay") yếu, trang trí có thể thấy vô nghĩa.
- Độ hài phụ thuộc vào chất lượng thoại và hoạt ảnh của khách bựa.
- Ngày 3–5 phút có thể bị cảm nhận như đồng hồ đếm ngược nếu trình bày không khéo.

### Technical Risks

- Đặt đồ bằng cảm ứng dễ vụng (ngón tay che, độ chính xác) — MEDIUM.
- Bố cục người chơi chặn lối khách — MEDIUM, giải bằng kiểm tra lối đi khi đặt.
- Hoạt ảnh nhiều nhân vật tốn hiệu năng hơn cả tiệm — giữ ít xương, ít khách cùng lúc.
- Phiên bản Unity chưa ghim: các chi tiết theo phiên bản **NOT ASSESSED** cho tới khi chạy `/setup-engine`.
- Lưu ảnh "Tiệm hôm nay" ra thư viện ảnh cần plugin và quyền — giữ trong game ở MVP.

### Market Risks

- Thể loại shop sim/tycoon có nhiều đối thủ (not researched).
- Thị trường "người Việt trước" có quy mô chưa rõ (not researched).
- Mô hình kiếm tiền chưa quyết.
- Google Play có thể yêu cầu thử nghiệm kín cho tài khoản nhà phát triển cá nhân mới trước khi phát hành, có thể thêm vài tuần (chưa xác minh — kiểm tra khi tới bước phát hành).

### Scope Risks

- PR-SCOPE trả về UNREALISTIC cho MVP ban đầu (dự kiến ~12 tuần so với "vài tuần"); đã thu nhỏ MVP theo khuyến nghị.
- Đồ họa 3D và hoạt ảnh thường tốn nhiều thời gian hơn code với người mới.
- Lần đầu làm game, lần đầu dùng Unity, lần đầu build mobile — rủi ro lịch trình cao.
- Giao diện (menu, tổng kết, danh mục trang trí, vùng an toàn tai thỏ) hay bị đánh giá thấp.
- Bản đầy đủ có thể cần 6–9 tháng, không phải 3–5.

### Open Questions

- Vòng bày hàng + bán có đủ chill và thỏa mãn không? → bản thử greybox tuần 1–2.
- Trang trí vào vị trí cố định có đủ cảm giác "gu của tui" không, hay cần lưới tự do sớm hơn? → playtest sau tuần 3.
- Khách "cục đất sét" hoạt ảnh bằng code có đủ dễ thương và bựa không? → tuần 4–5.
- Mô hình kiếm tiền (premium, F2P có quảng cáo, không kiếm tiền)? → quyết trước khi phát hành.
- Số giờ mỗi tuần dành cho dự án? (PR-SCOPE giả định 3–4 tuần làm bán thời gian đến toàn thời gian.)

---

## MVP Definition

**Core hypothesis**: Người chơi thấy vòng bày hàng → bán → tổng kết → trang trí đủ thư giãn
và thỏa mãn để muốn chơi "thêm một ngày nữa", và thấy việc trang trí tiệm là đáng làm.

**Required for MVP** (đã thu nhỏ theo PR-SCOPE, mục tiêu 4–6 tuần, chỉ Android):
1. Một tiệm ở bậc sạp đầu hẻm, camera 3/4 cố định.
2. Bày hàng lên kệ, khách vào lấy hàng, ra quầy; chạm để tính tiền.
3. Chu kỳ ngày 3–5 phút + màn tổng kết.
4. 4 loại hàng, 4 món trang trí đặt vào ~10 vị trí cố định (chỉ để đẹp).
5. Khách "cục đất sét" nảy tưng tưng, hoạt ảnh bằng code, biến thể màu.
6. Âm thanh ASMR và hình ảnh Hẻm Đất Sét (palette atlas).
7. Lưu/tải (JSON): tiền, hàng, bố cục, ngày.

**Explicitly NOT in MVP** (defer to later):
- Khách bựa (v0.2).
- Hàng đổ (v0.2, hoạt ảnh giả lập).
- Lưới đặt đồ tự do (v0.2).
- Khách quen bình luận về trang trí, ảnh "Tiệm hôm nay" (v0.2).
- Bậc tiệm tạp hóa (sau MVP).
- iOS (sau MVP).
- Thuê nhân viên, bậc cửa hàng hiện đại (bản sau).

### Scope Tiers (if budget/time shrinks)

Mỗi tầng kết thúc bằng một bản chơi được. Thứ tự: hệ thống rủi ro trước (greybox), rồi
đồ họa/âm thanh, rồi nội dung và các màn hài.

| Tier | Content | Features | Timeline |
| ---- | ---- | ---- | ---- |
| **Greybox loop** | Khối hộp, 1 kệ | Bày hàng, khách khối hộp vào mua, chạm tính tiền, ngày + tổng kết, lưu JSON, chạy trên Android | Tuần 1–2 |
| **Decorate** | + 4 đồ trang trí | Vị trí cố định, lưu/tải | Tuần 3 |
| **MVP** | Đồ họa đất sét, 4 hàng, khách cục đất sét | + âm thanh ASMR, palette atlas | Tuần 4–5 (đến 6) |
| **v0.2 / Vertical Slice** | + khách bựa đầu tiên, thêm hàng và đồ | Lưới tự do + kiểm tra lối đi, hàng đổ, bình luận khách quen, ảnh "Tiệm hôm nay" | +4–6 tuần |
| **Full Vision** | 1 hẻm, 2 bậc tiệm, ~20–25 hàng, ~30–40 đồ, 3–5 khách bựa | Tất cả tính năng trên, hoàn thiện, iOS | ~6–9 tháng tổng (solo) |

*Review:* TD-FEASIBILITY: CONCERNS (khả thi; lịch gấp; phiên bản engine NOT ASSESSED).
PR-SCOPE: UNREALISTIC cho MVP ban đầu → người dùng chọn thu nhỏ MVP, Android trước, hàng đổ
bằng hoạt ảnh giả lập. Kiểm chứng: bản greybox có một khách tính tiền chạy trên điện thoại
Android thật trước cuối tuần 2; nếu không, giãn lịch chính thức thay vì âm thầm cắt thêm.

---

## Next Steps

- [ ] Ghim phiên bản Unity và tài liệu tham chiếu (`/setup-engine unity`)
- [ ] **Prototype core idea** (`/prototype`) — kiểm tra vòng chơi có vui trước khi viết GDD
- [ ] Viết art bible từ Visual Identity Anchor (`/art-bible`)
- [ ] Kiểm tra concept (`/design-review design/gdd/game-concept.md`)
- [ ] Nếu prototype PROCEED: tách hệ thống (`/map-systems`)
- [ ] Thiết kế từng hệ thống (`/design-system [system-name]`)
- [ ] Kiến trúc và ADR (ADR đầu tiên: lưới đặt đồ + kiểm tra lối đi)
- [ ] Vertical slice (`/vertical-slice`) và playtest (`/playtest-report`)
- [ ] Lập milestone đầu tiên (`/sprint-plan new`)
