# Game Concept: Tạp Hóa Đầu Hẻm

*Created: 2026-12-07*
*Updated: 2026-12-07, sau 2 bản thử (xem "Kết quả bản thử")*
*Status: Draft*

## Elevator Pitch

> Game mô phỏng tạp hóa thư giãn trên điện thoại. Bạn điều khiển chủ tiệm đi đặt
> hàng, bê thùng lên kệ, tính tiền cho khách trong xóm và tự trang trí cái tiệm đầu
> hẻm theo gu mình, trong một con hẻm Việt bằng đất sét, nơi khách quen để ý cách
> bạn bày.

## Core Identity

| Aspect | Detail |
| ---- | ---- |
| **Genre** | Mô phỏng quản lý cửa hàng (shop sim / tycoon) theo kiểu arcade idle (điều khiển nhân vật đi bê hàng), kết hợp trang trí (cozy decorating) |
| **Platform** | Mobile: Android trước (MVP), iOS sau MVP |
| **Target Audience** | Người chơi Việt Nam thích sáng tạo và thư giãn (xem Target Player Profile) |
| **Player Count** | Một người chơi |
| **Session Length** | 10-30 phút, chơi liên tục và dừng lúc nào cũng được. Trời chuyển sáng, chiều, tối theo vòng 4 phút nhưng game không ngắt màn |
| **Monetization** | Chưa quyết |
| **Estimated Scope** | Medium (6-9 tháng, solo) cho bản đầy đủ; MVP 4-6 tuần |
| **Comparable Titles** | Các tycoon cửa hàng trên Roblox (vd. Retail Tycoon 2), game quản lý cửa hàng cozy trên mobile (vd. Good Pizza, Great Pizza), game arcade idle bán hàng trên mobile (vd. My Mini Mart). Doanh số và số người chơi: not researched |

## Core Fantasy

"Góc nhỏ ấm áp của riêng mình trong xóm, xây theo cách của mình."

Bạn nhận một sạp tạp hóa trống trơn ở đầu hẻm rồi tự tay biến nó thành cái tiệm
đúng gu mình. Game không có cách bày nào là "đúng" và không phạt ai vì bày "xấu".
Bạn bày, bạn bán, rồi ngồi ngắm tiệm trong nắng chiều 4 giờ, lúc bà hàng xóm ghé
qua khen chậu cây mới.

Người chơi chọn game này để thư giãn và tự thể hiện mà không bị áp lực, trong một
khung cảnh quen thuộc với người Việt. Ít game lấy bối cảnh này.

## Unique Hook

"Giống một game quản lý cửa hàng cozy, và con hẻm Việt trong game để ý cách bạn
trang trí."

- Khách quen trong xóm bình luận về đồ trang trí bạn đặt. Mỗi tối game chụp một
  ảnh "Tiệm hôm nay" để xem lại trong máy tính của tiệm *(provisional)*.
- Bối cảnh là xóm Việt: gạch bông, mái tôn, ghế nhựa, cửa cuốn, hàng hóa quen
  thuộc. Thể loại này hiếm khi dùng bối cảnh đó.
- Thỉnh thoảng một vị khách bựa ghé qua, gây một màn hài nhẹ và không làm người
  chơi mất gì.

Vì game nhìn thấy và phản hồi việc trang trí, trang trí trở thành phần thưởng
dù đồ trang trí không tăng chỉ số nào.

*Lựa chọn khác đã cân nhắc:* "Mở Cửa 24/7" (sưu tầm khách quái dị) có nhiều chất
liệu cho clip nhưng tốn nội dung. "Tiệm Của Tui" (chỉ trang trí) có nét riêng yếu.
Concept hiện tại lấy "Tạp Hóa Đầu Hẻm" làm nền và thêm 3-5 khách bựa từ "Mở Cửa 24/7".

## Player Experience Analysis (MDA Framework)

### Target Aesthetics (What the player FEELS)

| Aesthetic | Priority | How We Deliver It |
| ---- | ---- | ---- |
| **Expression** (self-expression, creativity) | 1 | Đặt đồ trang trí tự do, tự chọn hàng bán; game phản hồi bằng bình luận của khách và ảnh "Tiệm hôm nay" |
| **Submission** (relaxation, comfort zone) | 2 | Không thua, không đếm ngược, khách chờ bao lâu cũng được, dừng chơi lúc nào cũng được, âm thanh ASMR |
| **Sensation** (sensory pleasure) | 3 | Âm thanh êm (thùng đặt xuống, hàng bay lên kệ từng món, lon chạm kệ, gói snack sột soạt, tiếng "ting" của máy tính tiền), hình đất sét mềm, nắng chiều |
| **Fantasy** (make-believe, role-playing) | 4 | Làm chủ tiệm tạp hóa đầu hẻm, quen cả xóm |
| **Discovery** (exploration, secrets) | 5 | Gặp các vị khách bựa, mở khóa hàng và đồ trang trí mới |
| **Narrative** (drama, story arc) | 6 | Mạch truyện nhẹ: sạp nhỏ lên tiệm tạp hóa; khách quen có cá tính |
| **Challenge** (obstacle course, mastery) | N/A | Cố ý bỏ, vì xung đột với trụ cột Chill |
| **Fellowship** (social connection) | N/A | Bản đầu không chơi mạng |

### Key Dynamics (Emergent player behaviors)

- Người chơi sắp xếp lại tiệm chỉ vì muốn nó đẹp hơn, dù không được lợi gì.
- Người chơi chụp và khoe ảnh "Tiệm hôm nay", hoặc quay clip lúc khách bựa xuất hiện hay hàng đổ.
- Người chơi chơi thêm vài phút để đủ tiền mua món trang trí đang thèm.
- Người chơi thử bày hàng và đồ trang trí khác nhau để nghe khách quen nói gì.

### Core Mechanics (Systems we build)

1. Điều khiển chủ tiệm: joystick nổi hiện ra ở chỗ ngón tay chạm. Mọi tương tác diễn ra bằng cách đi tới hoặc đứng lên một vòng tròn trên sàn, không có nút hành động.
2. Đặt hàng và bê hàng: đứng ở máy tính để đặt thùng hàng bất cứ lúc nào. Vài giây sau thùng giao tới trước cửa. Chủ tiệm đi qua là nhặt thùng lên đầu (tối đa 2 thùng), đứng trước kệ cùng màu thì hàng tự bay lên kệ từng món.
3. Bán hàng: khách vào, lấy hàng trên kệ rồi xếp hàng ở quầy. Chủ tiệm đứng sau quầy thì khách được tính tiền lần lượt, kèm âm thanh và hiệu ứng kiểu ASMR. Khách chờ bao lâu cũng được.
4. Ngày và đêm: trời chuyển sáng, chiều, tối rồi sáng lại theo vòng 4 phút. Ban đêm đèn trong tiệm sáng lên và khách đến thưa hơn. Game không có màn tổng kết chặn ngang.
5. Trang trí: mua đồ trong máy tính, rồi vào chế độ trang trí riêng lúc nào cũng được. Khi trang trí, game tạm dừng, camera nhìn từ trên cao, người chơi kéo đồ đặt lên lưới. Đồ trang trí chỉ để đẹp.
6. Lên bậc tiệm: 2 bậc (sạp đầu hẻm, rồi tiệm tạp hóa); lên bậc vẫn giữ bố cục cũ.

## Player Motivation Profile

### Primary Psychological Needs Served

| Need | How This Game Satisfies It | Strength |
| ---- | ---- | ---- |
| **Autonomy** (freedom, meaningful choice) | Trang trí tự do, tự chọn bán gì và mua gì, không có cách bày "đúng" | Core |
| **Competence** (mastery, skill growth) | Tiệm lớn dần, tiền tăng, kệ gọn đẹp, mở khóa bậc tiệm | Supporting |
| **Relatedness** (connection, belonging) | Khách quen trong xóm nhận ra và bình luận về tiệm; khách bựa có cá tính | Supporting |

### Player Type Appeal (Bartle Taxonomy)

- [x] **Achievers** (goal completion, collection, progression). How: mở khóa đồ trang trí, hàng hóa và bậc tiệm; gặp đủ khách bựa
- [x] **Explorers** (discovery, understanding systems, finding secrets). How: thử xem khách phản ứng thế nào với từng kiểu trang trí; tìm khách bựa hiếm
- [ ] **Socializers** (relationships, cooperation, community). How: chỉ gián tiếp, qua ảnh và clip chia sẻ bên ngoài game
- [ ] **Killers/Competitors** (domination, PvP, leaderboards). How: không phục vụ (anti-pillar)

Theo mô hình Quantic Foundry, người chơi chính thuộc nhóm Creative (Design) và
Immersion/Fantasy, nhóm phụ là Completion (thích sưu tầm). Game không dành cho
người thích cạnh tranh, xếp hạng hay tối ưu lợi nhuận gắt gao.

### Flow State Design

- **Onboarding curve**: Game không có chữ hướng dẫn. Lúc mở game đã có sẵn một thùng
  mì trước cửa, và một dấu chỉ nhấp nhô dẫn người chơi đi lần lượt: thùng hàng, kệ
  cùng màu, quầy tính tiền, máy tính. Khi người chơi mua đồ trang trí đầu tiên thì
  được tặng thêm 1 món *(provisional)*.
- **Difficulty scaling**: Game không khó dần lên. Thay vào đó, mỗi giai đoạn có thêm
  loại hàng, thêm khách mỗi ngày, thêm đồ trang trí và bậc tiệm mới.
- **Feedback clarity**: Người chơi thấy mình tiến bộ qua số tiền nhảy lên sau mỗi lượt khách, biểu cảm vui
  của khách, bình luận của khách quen và ảnh "Tiệm hôm nay" so với hôm trước.
- **Recovery from failure**: Game không có thất bại. Khách chờ lâu thì thong thả đi
  ra, không mất tiền. Hàng đổ không mất hàng.

## Core Loop

### Moment-to-Moment (30 seconds)

Chủ tiệm đi vòng quanh tiệm: nhặt thùng hàng ở cửa, bê tới kệ cùng màu và đứng đó
nhìn hàng bay lên kệ từng món, rồi quay về quầy để khách trong hàng trả tiền lần
lượt, nghe tiếng "ting" và đồng xu rơi lách cách. Kệ vơi dần nên người chơi phải
để ý món nào sắp hết. Âm thanh và hình ảnh mềm kiểu ASMR làm vòng đi này dễ chịu
ngay cả khi lặp lại.

### Short-Term (5-15 minutes)

Người chơi tự chia việc giữa ba chỗ: máy tính (đặt hàng), kệ (bày hàng) và quầy
(tính tiền). Không ai bắt làm theo thứ tự, và khách chờ bao lâu cũng được. Trong
lúc đó trời chuyển từ sáng sang tối theo vòng 4 phút. Tiền tích dần cho tới khi đủ
mua món trang trí đang thèm, rồi người chơi vào chế độ trang trí để đặt nó vào tiệm.
Từ v0.2 thỉnh thoảng có một vị khách bựa.

### Session-Level (30-120 minutes)

Trên điện thoại, một buổi chơi thường dài 10-30 phút. Game chạy liên tục, không có
màn tổng kết, nên người chơi tắt lúc nào cũng được và mở lại thì tiệm vẫn như cũ.
Họ quay lại vì một món đồ sắp mua được, một vị khách bựa chưa gặp hoặc một bậc tiệm
sắp mở.

### Long-Term Progression

Tiệm có 2 bậc: sạp đầu hẻm, rồi tiệm tạp hóa. Mỗi bậc mở thêm diện tích, kệ, loại
hàng và đồ trang trí, và bố cục cũ được giữ nguyên. Mục tiêu dài hạn là một cái tiệm
hoàn chỉnh theo phong cách riêng. Người chơi "xong" game khi lên bậc cao nhất, nhưng
vẫn trang trí tiếp được. Thuê nhân viên và bậc cửa hàng hiện đại để dành cho bản sau.

### Retention Hooks

- **Curiosity**: khách bựa chưa gặp, đồ trang trí và hàng hóa chưa mở khóa.
- **Investment**: cái tiệm mình đã bỏ công trang trí, được lưu lại.
- **Social**: ảnh "Tiệm hôm nay" và clip khoảnh khắc bựa để chia sẻ bên ngoài game.
- **Mastery**: chỉ ở mức nhẹ, như bày kệ gọn đẹp hơn; không có bảng xếp hạng.

## Game Pillars

### Pillar 1: Chill như ASMR

Game không có áp lực hay hình phạt. Âm thanh, hiệu ứng và cả các hệ thống đều mềm.

*Design test*: Khách chờ lâu ở quầy thì bỏ đi giận dữ và làm mất doanh thu, hay vẫn
vui vẻ chờ tiếp hoặc thong thả đi ra mà không ai bị phạt? Trụ cột này chọn cách thứ
hai.

### Pillar 2: Tiệm của tui, gu của tui

Người chơi tự quyết định cửa hàng trông thế nào, và game cho thấy nó nhận ra điều
đó: khách quen bình luận về đồ trang trí, mỗi tối có ảnh "Tiệm hôm nay". Đồ trang
trí chỉ để đẹp và không tăng chỉ số. Lên bậc tiệm vẫn giữ nguyên đồ và bố cục.

*Design test*: Khi phân vân giữa một bố cục cố định hiệu quả hơn và cho đặt tự do,
chọn đặt tự do, kể cả khi kém hiệu quả.

### Pillar 3: Bựa mà dễ thương

Khi khách bựa gây rắc rối, người chơi được một tràng cười và không bao giờ mất gì.
Khách bựa hiếm, chỉ 3-5 vị. Hàng đổ không mất hàng. Game không đùa chế giễu một nhóm
người nào (vùng miền, giọng nói, tầng lớp).

*Design test*: Thằng nhóc trộm kẹo thì rượt đuổi và phạt, hay nhún vai cười cho qua?
Chọn nhún vai cười cho qua.

### Pillar 4: Hơi thở xóm Việt

Game làm cho người Việt trước. Hàng hóa, biển hiệu, câu thoại và trò đùa đều đậm chất
Việt. Tiệm có 2 bậc (sạp đầu hẻm, rồi tiệm tạp hóa) và không có bậc cửa hàng tiện lợi
kiểu chuỗi, vì bậc đó dễ làm mất chất xóm.

*Design test*: Giữa một món quen với người Việt và một món dễ hiểu với người nước
ngoài, chọn món quen với người Việt.

### Quy tắc về tiền

Tiền dùng để mua những thứ giúp người chơi thể hiện gu mình: hàng mới, đồ trang trí,
nâng bậc tiệm. Game không dùng tiền để chấm điểm hay chê người chơi.

### Cách xử lý giằng co giữa các trụ cột

- Chill và xóm Việt: hẻm thật thì ồn, nên tiếng xe và tiếng rao được lọc thành âm nền êm.
- Chill và bựa: hàng đổ là khoảnh khắc đặc trưng của game. Hàng rơi lộp độp, lăn lóc
  buồn cười, không có tiếng đổ vỡ gắt.
- Tiệm của tui và nâng bậc: lên bậc giữ nguyên bố cục.
- Xóm Việt và cửa hàng hiện đại: bậc cửa hàng hiện đại nằm ngoài phạm vi hiện tại.

### Anti-Pillars (What This Game Is NOT)

- **NOT thua cuộc hay phá sản**: phá trụ cột Chill như ASMR.
- **NOT đếm ngược hay chạy đua thời gian gắt**: phá trụ cột Chill như ASMR. Vòng ngày đêm 4 phút chỉ đổi ánh sáng, không đếm giờ và không ngắt màn.
- **NOT ép bố cục "đúng" hay phạt trang trí xấu**: phá trụ cột Tiệm của tui, gu của tui.
- **NOT chơi mạng hay PvP ở bản đầu**: vỡ phạm vi và tạo áp lực so sánh.
- **NOT hài thô tục hay chế giễu**: phá trụ cột Bựa mà dễ thương.
- **NOT thuê nhân viên trong bản đầu**: không phục vụ trụ cột nào và làm giảm thao tác chính của người chơi; để dành cho bản sau.

*Review:* CD-PILLARS trả về CONCERNS. Các trụ cột trên đã sửa theo yêu cầu: Pillar 1
mở rộng sang hệ thống, Pillar 2 có cách phản hồi trang trí cụ thể, Pillar 3 có phép
thử theo hậu quả, Pillar 4 đã chốt số bậc tiệm và đối tượng người chơi, và có thêm quy
tắc về tiền.

## Visual Identity Anchor

Hướng hình ảnh: "Hẻm Đất Sét" (Clay Alley Diorama). AD-CONCEPT-VISUAL: STRONG; người
dùng chọn hướng này.

Quy tắc hình ảnh: *mọi thứ trong hẻm trông như bóp được, không có góc nhọn và không
có bóng gắt.*

Nguyên tắc hỗ trợ:

1. Trông như đồ chơi đất sét mô phỏng một con hẻm thật, nhìn từ camera 3/4 bám theo
   chủ tiệm (chế độ trang trí thì nhìn từ trên cao), dưới nắng chiều 4 giờ ấm và xiên.
   Tường phía gần camera cắt thấp để không che tiệm. *Phép thử:* giữa chi tiết chân thực và hình khối
   mềm đơn giản, chọn hình khối mềm.
2. Nhân vật tròn, thấp, nặng phần dưới (dáng quả lê hoặc bánh bao, cao khoảng 2,5 đầu),
   tay kiểu găng, mắt chấm. Dáng này khác kiểu chibi đầu to. Không chép tỉ lệ, trang
   phục hay giao diện của game tham khảo. *Phép thử:* giữa dáng giống một game có sẵn
   và dáng riêng, chọn dáng riêng.
3. Chuyển động co giãn (squash & stretch). Hàng đổ thì lắc lư và bẹp lại khi chạm đất,
   không bao giờ vỡ. *Phép thử:* giữa hiệu ứng vỡ tan và nảy bẹp, chọn nảy bẹp.

Màu sắc:
- Mọi model dùng chung một ảnh màu (palette atlas), tô màu phẳng hoặc vertex color,
  không vẽ texture riêng.
- Màu lấy từ hẻm thật: tường vàng vôi, cửa sắt và song cửa xanh ngọc phai, gạch bông
  và đất nung, mái tôn xanh, hoa giấy hồng làm điểm nhấn.
- Cảnh vật dùng màu dịu và ấm. Hàng hóa và những thứ chạm được dùng màu tươi (lấy từ
  hướng "Bao Bì Rực Rỡ").
- Theo vòng ngày đêm, ánh sáng chuyển sang cam hoàng hôn rồi tím đèn lồng, nên người
  chơi biết giờ trong ngày mà không cần nhìn giao diện.
- Giao diện tối giản như game mobile: số tiền góc trên, joystick nổi, bảng máy tính chỉ
  hiện khi đứng ở máy tính, nút trang trí góc dưới. Dùng biểu tượng và con số thay cho
  chữ; chỉ ghi tên ở chỗ người chơi cần biết đó là món gì.
- Đồ trang trí lấy màu từ bảng màu chọn sẵn, không cho chọn RGB tự do, để tiệm luôn hài
  hòa *(provisional: art-director khuyến nghị, chốt ở /art-bible)*.
- Chữ viết tay kiểu "Sổ Tay Xóm" chỉ dùng cho giao diện và biển hiệu *(provisional)*.
- Không dùng bao bì của thương hiệu thật; hàng hóa là bản nhại tự vẽ.

## Inspiration and References

| Reference | What We Take From It | What We Do Differently | Why It Matters |
| ---- | ---- | ---- | ---- |
| Tycoon cửa hàng trên Roblox / Retail Tycoon 2 | Vòng kiếm tiền, nâng cấp, mở rộng; tự làm trước rồi mới tự động hóa | Tập trung vào thể hiện và thư giãn thay vì tối ưu lợi nhuận; bối cảnh xóm Việt | Người dùng đã chơi và thích thể loại này; vòng tiến triển của nó giữ chân người chơi |
| Good Pizza, Great Pizza | Shop sim cozy trên mobile, khách có cá tính, chơi theo ngày | Trang trí tự do có phản hồi; 3D đất sét; không khí Việt | Cho thấy shop sim nhẹ nhàng hợp với điện thoại |
| Game xã hội mobile low-poly chibi (vd. Play Together) | Cảm giác 3D low-poly dễ thương, màu tươi | Dáng nhân vật riêng (quả lê, bánh bao); không chép tỉ lệ, trang phục hay UI | Người dùng nêu game này làm tham chiếu phong cách |

**Non-game inspirations**: tiệm tạp hóa đầu hẻm ở Việt Nam (ghế nhựa, cửa cuốn, gạch
bông, mái tôn, dây điện chằng chịt, hoa giấy); video ASMR sắp xếp đồ; mô hình đất sét
và đồ chơi vinyl.

## Target Player Profile

| Attribute | Detail |
| ---- | ---- |
| **Age range** | 13-30 *(guessed)* |
| **Gaming experience** | Casual đến mid-core |
| **Time availability** | 10-30 phút mỗi lần, trên điện thoại, sau giờ học hoặc giờ làm |
| **Platform preference** | Mobile (Android trước) |
| **Current games they play** | Tycoon trên Roblox, game quản lý và trang trí cozy trên mobile; cả game thi đấu (LMHT, Valorant, CS), nên họ cần một game nhẹ nhàng để nghỉ |
| **What they're looking for** | Một chỗ thư giãn để tự sáng tạo, trong bối cảnh quen thuộc với người Việt |
| **What would turn them away** | Áp lực thời gian, bị phạt hay bị thua, quảng cáo hoặc pay-to-win dồn dập, hài thô tục |

## Technical Considerations

| Consideration | Assessment |
| ---- | ---- |
| **Recommended Engine** | Unity 6000.6.8f1 (Unity 6.6), người dùng chọn và đã ghim bằng `/setup-engine`. TD-FEASIBILITY đánh giá Unity hợp với game 3D trên mobile, có nhiều tài liệu và asset |
| **Key Technical Challenges** | Joystick nổi và điều khiển nhân vật bằng cảm ứng; đặt đồ bằng cảm ứng; khách tìm đường trong bố cục do người chơi tạo; lưu và tải bố cục; hiệu năng và pin trên điện thoại; lần đầu dùng Unity và lần đầu build cho mobile |
| **Art Style** | 3D stylized low-poly kiểu "đất sét" |
| **Art Pipeline Complexity** | Low-Medium: một palette atlas, màu phẳng; asset pack CC0 tô lại màu; MVP dùng khách "cục đất sét" có hoạt ảnh viết bằng code, không cần rig xương |
| **Audio Needs** | Moderate: âm thanh ASMR là một trụ cột nên cần tinh chỉnh nhiều; có thể dùng gói âm thanh có giấy phép |
| **Networking** | None |
| **Content Volume** | MVP: 4 loại hàng, 5 đồ trang trí, 1 tiệm. Bản đầy đủ: 1 hẻm, 2 bậc tiệm, khoảng 20-25 loại hàng, 30-40 đồ trang trí, 3-5 khách bựa |
| **Procedural Systems** | Không có; chỉ đổi màu và phụ kiện cho khách thường |

Hướng kỹ thuật TD-FEASIBILITY đề xuất (provisional, sẽ chốt bằng ADR):
- Chế độ "Trang trí" riêng, mở lúc nào cũng được bằng nút góc dưới; game tạm dừng trong lúc trang trí. Kéo đồ từ khay ra lưới, ô xanh là đặt được, ô đỏ là không; chạm vào món đã đặt để xoay 90°; kéo món đồ về khay để cất. Bản thử 2 đã làm cách này; nút hoàn tác để sau.
- Đặt đồ trên lưới và kiểm tra lối đi (flood fill từ cửa): không cho đặt nếu món đồ chặn đường tới quầy hoặc kệ. Nên viết thành ADR đầu tiên.
- Khách tìm đường bằng grid A* hoặc BFS trên chính lưới đặt đồ, không dùng NavMesh.
- Hàng đổ dùng hoạt ảnh giả lập (người dùng chọn), không dùng vật lý thật.
- Lưu bằng JSON có số phiên bản định dạng; lưu vài phút một lần, khi thoát chế độ trang trí và khi app chuyển xuống nền (game không còn mốc cuối ngày).
- Chủ tiệm dùng CharacterController có trọng lực, sàn có va chạm. Bản thử 2 từng bị lỗi nhân vật trượt lên mặt quầy khi sàn không có va chạm.
- URP cấu hình cho mobile, khóa 30 fps, 1 đèn, bóng đơn giản, không post-processing.
- Ngân sách: dưới 150 draw call, dưới 100k tam giác trên màn hình, dưới 8-10 khách có hoạt ảnh cùng lúc, 33 ms mỗi khung hình trên máy Android tầm trung (khoảng 2021 trở về sau).
- Build lên điện thoại Android thật ngay tuần 1.

## Risks and Open Questions

### Design Risks

- Không có thua cuộc nên vòng chơi có thể nhạt và lặp lại sau vài ngày. Bản thử 1 (chỉ chạm màn hình) bị nhận xét "hơi đơn thuần"; bản thử 2 (điều khiển nhân vật) được nhận xét "cuốn hơn", nhưng mới có một người chơi thử là chính người làm game.
- Kiểu game bê thùng, xếp kệ, chạy liên tục đã có rất nhiều game trên mobile, nên cách chơi khó tạo nét riêng. Nét riêng phải đến từ chất xóm Việt, giọng bựa mà dễ thương, âm thanh ASMR và trang trí.
- Đồ trang trí chỉ để đẹp. Nếu phản hồi của game (bình luận của khách, ảnh "Tiệm hôm nay") yếu, người chơi có thể thấy trang trí vô nghĩa.
- Độ hài phụ thuộc vào chất lượng thoại và hoạt ảnh của khách bựa.
- Kinh tế dễ lệch: ở bản thử 1, ngày thứ 2 kiếm được 208k trong khi dự tính khoảng 80k, nên mục tiêu để dành tiền mất ý nghĩa. Cần cân bằng giá lại khi có đủ đồ trang trí.

### Technical Risks

- Đặt đồ bằng cảm ứng dễ vụng vì ngón tay che màn hình và khó chính xác. Mức MEDIUM.
- Bố cục người chơi tạo có thể chặn đường đi của khách. Mức MEDIUM; xử lý bằng kiểm tra lối đi khi đặt đồ.
- Hoạt ảnh nhiều nhân vật có thể tốn hiệu năng hơn cả cái tiệm; giữ ít xương và ít khách cùng lúc.
- Đã ghim Unity 6000.6.8f1, nhưng tài liệu tham chiếu trong `docs/engine-reference/unity/` mới chỉ được cập nhật một phần cho 6.6; các API của bản 6.4 trở lên phải đối chiếu tài liệu Unity trước khi dùng.
- Lưu ảnh "Tiệm hôm nay" vào thư viện ảnh của máy cần plugin và quyền truy cập, nên ở MVP ảnh chỉ nằm trong game.

### Market Risks

- Thể loại shop sim và tycoon có nhiều đối thủ (not researched).
- Chưa rõ quy mô thị trường khi làm "cho người Việt trước" (not researched).
- Chưa quyết mô hình kiếm tiền.
- Google Play có thể bắt tài khoản nhà phát triển cá nhân mới chạy thử nghiệm kín trước khi phát hành, làm chậm thêm vài tuần (chưa xác minh; kiểm tra khi tới bước phát hành).

### Scope Risks

- PR-SCOPE trả về UNREALISTIC cho MVP ban đầu (ước tính khoảng 12 tuần, so với mục tiêu "vài tuần"). MVP đã được thu nhỏ theo khuyến nghị.
- Với người mới, đồ họa 3D và hoạt ảnh thường tốn thời gian hơn code.
- Đây là game đầu tiên, lần đầu dùng Unity và lần đầu build cho mobile, nên rủi ro trễ lịch cao.
- Giao diện (menu, bảng máy tính, khay trang trí, biểu tượng hàng hóa, vùng an toàn quanh tai thỏ) hay bị ước tính thiếu.
- Bản đầy đủ có thể cần 6-9 tháng, nhiều hơn mức 3-5 tháng ước tính ban đầu.

### Open Questions

- ~~Vòng bày hàng và bán hàng có đủ thư giãn và đã tay không?~~ Đã trả lời bằng 2 bản thử: thư giãn thì có, đã tay thì cần điều khiển nhân vật (xem "Kết quả bản thử").
- ~~Đặt đồ vào vị trí cố định hay lưới tự do?~~ Người dùng chọn lưới tự do trong chế độ trang trí riêng.
- Người chơi khác (không phải người làm game) có tự muốn chơi tiếp không? Cần ít nhất 2-3 người chơi thử bản 2 mà không ai hướng dẫn.
- Bảng đặt hàng sẽ cho biết món hàng bằng cách nào: hình thu nhỏ của món, tên, hay cả hai? Bản thử 2 chỉ có chấm màu và tên.
- Khách "cục đất sét" có hoạt ảnh viết bằng code có đủ dễ thương và bựa không? Kiểm tra ở tuần 4-5.
- Chọn mô hình kiếm tiền nào: trả tiền một lần, miễn phí có quảng cáo, hay không kiếm tiền? Quyết trước khi phát hành.
- Mỗi tuần dành được bao nhiêu giờ cho dự án? PR-SCOPE ước tính với giả định 3-4 tuần làm từ bán thời gian đến toàn thời gian.

## Kết quả bản thử

Hai bản thử greybox làm trong Unity ngày 2026-12-07. Code nằm ở `Assets/_Prototype/`
và sẽ không được dùng lại cho bản thật.

**Bản thử 1 (LoopConcept), kết luận ĐỔI HƯỚNG.** Người chơi chạm vào kệ để bày hàng,
chạm vào khách để tính tiền. Mỗi ngày dài 3 phút, cuối ngày có màn tổng kết để nhập
hàng và mua chậu cây. Người làm game chơi 3 ngày: không bối rối, thấy thư giãn và
không áp lực, nhưng thấy "hơi đơn thuần". Họ muốn tự điều khiển nhân vật, đặt hàng
lúc nào cũng được rồi tự bê thùng đi xếp kệ. Màn kết ca từng ngày tạo cảm giác như
game PC, còn game mobile thường chạy liên tục. Tiền cũng quá dễ kiếm: ngày 2 kiếm
được 208k so với dự tính khoảng 80k. Ảnh chụp lưu ở
`production/qa/evidence/2026-12-07-loop-proto1-*.png`.

**Bản thử 2 (CarryConcept), kết luận LÀM TIẾP.** Chủ tiệm đi bằng joystick nổi; đứng
ở máy tính để đặt hàng và mua đồ trang trí; thùng hàng rơi xuống trước cửa; đi qua là
nhặt, đứng trước kệ cùng màu là hàng tự lên kệ; đứng sau quầy là khách được tính tiền.
Trời chuyển ngày đêm theo vòng 4 phút, không có màn tổng kết. Chế độ trang trí riêng
có lưới kéo thả. Người làm game thấy bản này "cuốn hơn" và chốt hướng này. Các điểm
đã sửa trong lúc chơi thử: nhân vật trượt lên mặt quầy, camera để quá xa, đồ trang trí
chuyển từ vòng tròn trên sàn sang mua trong máy tính.

Giao diện giữ tối giản theo cách các game arcade idle trên mobile thường làm: tiền ở
góc trên, joystick hiện ở chỗ ngón tay chạm, và bảng chỉ hiện khi đứng đúng chỗ.

## MVP Definition

**Core hypothesis**: Người chơi thấy việc đi đặt hàng, bê hàng lên kệ, tính tiền và
trang trí tiệm đủ thư giãn và cuốn để tự chơi thêm mà không cần ai nhắc, và thấy trang
trí tiệm là việc đáng làm.

**Required for MVP** (đã thu nhỏ theo PR-SCOPE; mục tiêu 4-6 tuần, chỉ Android):
1. Một tiệm ở bậc sạp đầu hẻm, camera 3/4 bám theo chủ tiệm.
2. Chủ tiệm đi bằng joystick nổi; tương tác bằng vòng tròn trên sàn.
3. Máy tính để đặt hàng; thùng hàng giao tới cửa; bê thùng (tối đa 2) tới kệ cùng màu để bày hàng.
4. Khách vào lấy hàng và xếp hàng ở quầy; chủ tiệm đứng sau quầy để tính tiền.
5. Chơi liên tục với vòng ngày đêm 4 phút, không có màn tổng kết.
6. 4 loại hàng và 5 món trang trí, mua trong máy tính, đặt bằng chế độ trang trí riêng trên lưới (chỉ để đẹp). Các khu kệ, quầy, máy tính, chỗ giao hàng và lối xếp hàng bị chặn sẵn.
7. Khách "cục đất sét" nảy tưng tưng, hoạt ảnh viết bằng code, có nhiều màu.
8. Âm thanh ASMR và hình ảnh Hẻm Đất Sét (palette atlas).
9. Lưu và tải bằng JSON: tiền, hàng trên kệ, thùng chưa bê, đồ trang trí và vị trí của chúng.

**Explicitly NOT in MVP** (defer to later):
- Khách bựa (v0.2).
- Hàng đổ (v0.2, dùng hoạt ảnh giả lập).
- Kiểm tra lối đi khi đặt đồ (flood fill từ cửa) và khách tìm đường quanh đồ trang trí (v0.2). Ở MVP đồ trang trí không có va chạm, khách đi xuyên qua.
- Khách quen bình luận về trang trí, ảnh "Tiệm hôm nay" (v0.2).
- Bậc tiệm tạp hóa (sau MVP).
- iOS (sau MVP).
- Thuê nhân viên, bậc cửa hàng hiện đại (bản sau).

### Scope Tiers (if budget/time shrinks)

Mỗi tầng kết thúc bằng một bản chơi được. Làm các hệ thống rủi ro trước bằng
greybox, sau đó tới đồ họa và âm thanh, cuối cùng là nội dung và các màn hài.

| Tier | Content | Features | Timeline |
| ---- | ---- | ---- | ---- |
| **Greybox loop** | Khối hộp, 4 kệ | Joystick, máy tính đặt hàng, bê thùng, khách khối hộp vào mua, đứng ở quầy tính tiền, vòng ngày đêm, lưu JSON, chạy trên Android | Tuần 1-2 |
| **Decorate** | Thêm 5 đồ trang trí | Mua trong máy tính, chế độ trang trí trên lưới, lưu và tải | Tuần 3 |
| **MVP** | Đồ họa đất sét, 4 loại hàng, khách cục đất sét | Thêm âm thanh ASMR, palette atlas | Tuần 4-5 (có thể tới 6) |
| **v0.2 / Vertical Slice** | Thêm khách bựa đầu tiên, thêm hàng và đồ trang trí | Kiểm tra lối đi khi đặt đồ, khách tìm đường quanh đồ trang trí, hàng đổ, bình luận của khách quen, ảnh "Tiệm hôm nay" | Thêm 4-6 tuần |
| **Full Vision** | 1 hẻm, 2 bậc tiệm, khoảng 20-25 loại hàng, 30-40 đồ trang trí, 3-5 khách bựa | Tất cả tính năng trên, hoàn thiện, iOS | Tổng khoảng 6-9 tháng (solo) |

*Review:* TD-FEASIBILITY trả về CONCERNS: khả thi nhưng lịch gấp; lúc review chưa ghim
phiên bản engine nên phần phụ thuộc phiên bản là NOT ASSESSED. PR-SCOPE trả về
UNREALISTIC cho MVP ban đầu, và người dùng chọn thu nhỏ MVP, làm Android trước, làm
hàng đổ bằng hoạt ảnh giả lập. Mốc kiểm chứng: trước cuối tuần 2, bản greybox có một
khách tính tiền chạy được trên điện thoại Android thật. Nếu trễ mốc này, giãn lịch
một cách chính thức chứ không lặng lẽ cắt thêm tính năng.

## Next Steps

- [x] Ghim phiên bản Unity và tài liệu tham chiếu (`/setup-engine unity`): đã ghim 6000.6.8f1
- [x] Làm bản thử vòng chơi chính (`/prototype`): bản 1 ĐỔI HƯỚNG, bản 2 LÀM TIẾP
- [ ] Cho 2-3 người khác chơi thử bản 2 mà không hướng dẫn
- [ ] Viết art bible từ Visual Identity Anchor (`/art-bible`)
- [ ] Kiểm tra concept (`/design-review design/gdd/game-concept.md`)
- [ ] Nếu bản thử PROCEED: tách hệ thống (`/map-systems`)
- [ ] Thiết kế từng hệ thống (`/design-system [system-name]`)
- [ ] Kiến trúc và ADR (ADR đầu tiên: lưới đặt đồ và kiểm tra lối đi)
- [ ] Vertical slice (`/vertical-slice`) và playtest (`/playtest-report`)
- [ ] Lập milestone đầu tiên (`/sprint-plan new`)
