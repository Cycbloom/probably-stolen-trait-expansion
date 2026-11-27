from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


WIDTH, HEIGHT = 1600, 1000
FONTS = Path('C:/Windows/Fonts')
OUTPUT = Path(__file__).with_name('gallery')
IVORY, TEAL, GOLD = '#FFF1D6', '#80D8CB', '#F4BC65'
MUTED, BORDER = '#AABFCA', '#455864'


def font(size, *, chinese=False, bold=False):
    if chinese:
        name = 'msyhbd.ttc' if bold else 'msyh.ttc'
    else:
        name = 'segoeuib.ttf' if bold else 'segoeui.ttf'
    return ImageFont.truetype(str(FONTS / name), size)


def base():
    image = Image.new('RGB', (WIDTH, HEIGHT))
    draw = ImageDraw.Draw(image)
    for y in range(HEIGHT):
        t = y / (HEIGHT - 1)
        draw.line((0, y, WIDTH, y), fill=(int(14 + 12*t), int(23 + 7*t), int(33 + 1*t)))
    for y in range(0, HEIGHT, 7):
        draw.line((0, y, WIDTH, y), fill='#172532')
    draw.rectangle((40, 40, WIDTH-41, HEIGHT-41), outline=BORDER, width=2)
    draw.rectangle((40, 40, 239, 45), fill=TEAL)
    draw.text((84, 79), '特质进阶', font=font(27, chinese=True, bold=True), fill=TEAL)
    draw.text((212, 85), 'TRAIT RANKS', font=font(22, bold=True), fill=MUTED)
    draw.line((84, 886, WIDTH-84, 886), fill=BORDER, width=2)
    draw.text((84, 910), '效果示意  /  FEATURE GUIDE', font=font(23, chinese=True), fill=MUTED)
    draw.text((WIDTH-84, 913), 'CYCBLOOM', font=font(22, bold=True), fill=IVORY, anchor='ra')
    return image, draw


def heading(draw, zh, en, detail):
    draw.text((80, 145), zh, font=font(86, chinese=True, bold=True), fill=IVORY)
    draw.text((86, 261), en, font=font(34, bold=True), fill=TEAL)
    draw.text((86, 329), detail, font=font(30, chinese=True), fill=MUTED)


def panel(draw, x, y, w, h, accent):
    draw.rounded_rectangle((x, y, x+w, y+h), radius=18, fill='#202F3A', outline=BORDER, width=2)
    draw.rounded_rectangle((x+19, y+26, x+26, y+h-26), radius=3, fill=accent)


def flow():
    image, draw = base()
    heading(draw, '在原格升级', 'UPGRADE IN THE SAME SLOT', '新游戏 → 特性 → 可用特性')
    steps = (
        ('I', '选中原版特性', 'Select a vanilla trait.', TEAL),
        ('II', '点击上方原格', 'Click its original slot.', TEAL),
        ('III', '有三级时继续升', 'Upgrade again if available.', GOLD),
    )
    for index, (rank, zh, en, color) in enumerate(steps):
        x = 84 + index * 485
        panel(draw, x, 438, 436, 339, color)
        draw.rounded_rectangle((x+50, 478, x+216, 606), 15, outline=color, width=3, fill='#14232E')
        draw.text((x+132, 544), rank, font=font(74, bold=True), fill=color, anchor='mm')
        draw.text((x+50, 642), zh, font=font(43, chinese=True, bold=True), fill=IVORY)
        draw.text((x+52, 714), en, font=font(25), fill=MUTED)
        if index < 2:
            draw.line((x+444, 601, x+477, 601), fill=BORDER, width=4)
            draw.polygon(((x+477, 601), (x+465, 592), (x+465, 610)), fill=BORDER)
    draw.text((86, 823), '已选栏和状态页显示当前等级，金色角标标记最高级。', font=font(26, chinese=True), fill=MUTED)
    return image


def effects():
    image, draw = base()
    heading(draw, '四种开局变化', 'FOUR WAYS TO START', '40 项二级特性 · 8 项可继续升到三级')
    options = (
        ('警觉 II', 'VIGILANT II', '警报器内装传输模组', 'Alarm with a preinstalled transmitter', TEAL),
        ('巧手 II', 'HANDY II', '六格工具箱，装好六件工具', 'Six unlocked slots for six starting tools', TEAL),
        ('黄金地段 III', 'PRIME REAL ESTATE III', '每天多 3 名普通顾客', '+3 regular customers per day', GOLD),
        ('囤积癖 III', 'HOARDER III', '开局的休息堆和服务堆各需 20 次', '20 steps per starting rest or service pile', GOLD),
    )
    for index, (zh, en, detail, translation, color) in enumerate(options):
        x = 84 + (index % 2) * 732
        y = 416 + (index // 2) * 224
        panel(draw, x, y, 700, 200, color)
        draw.text((x+50, y+24), zh, font=font(41, chinese=True, bold=True), fill=IVORY)
        draw.text((x+51, y+81), en, font=font(20, bold=True), fill=color)
        draw.text((x+50, y+116), detail, font=font(31, chinese=True), fill=IVORY)
        draw.text((x+51, y+160), translation, font=font(21), fill=MUTED)
    return image


if __name__ == '__main__':
    OUTPUT.mkdir(exist_ok=True)
    flow().save(OUTPUT / '01-upgrade-flow.jpg', quality=93, optimize=True)
    effects().save(OUTPUT / '02-example-effects.jpg', quality=93, optimize=True)
