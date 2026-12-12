window.nightMarketPinball = (() => {
    let canvas;
    let context;
    let pins = [];
    let slots = [];

    const board = {
        left: 40,
        right: 690,
        top: 150,
        bottom: 860,
        dividerX: 630,
        dividerTop: 250,
        slotTop: 748
    };

    // Canvas coordinates for the physical board top are offset in the game
    // model; drawing uses the same logical space and paints the paifang in
    // the reserved area above it.
    const drawTop = 110;

    function init(canvasId, pinData, slotData) {
        canvas = document.getElementById(canvasId);
        context = canvas.getContext('2d');
        pins = pinData;
        slots = slotData;
    }

    function loadLeaderboard(key) {
        return window.localStorage.getItem(key);
    }

    function saveLeaderboard(key, json) {
        window.localStorage.setItem(key, json);
    }

    function roundedRect(x, y, width, height, radius) {
        context.beginPath();
        context.moveTo(x + radius, y);
        context.arcTo(x + width, y, x + width, y + height, radius);
        context.arcTo(x + width, y + height, x, y + height, radius);
        context.arcTo(x, y + height, x, y, radius);
        context.arcTo(x, y, x + width, y, radius);
        context.closePath();
    }

    function drawBackground() {
        const gradient = context.createLinearGradient(0, 0, 0, 920);
        gradient.addColorStop(0, '#efe3c2');
        gradient.addColorStop(.45, '#e3d0a8');
        gradient.addColorStop(1, '#cbb27f');
        context.fillStyle = gradient;
        context.fillRect(0, 0, 720, 920);

        drawInkMountains();
        drawPaifang();
    }

    function drawInkMountains() {
        context.save();

        const layers = [
            { y: 150, color: 'rgba(62, 78, 72, .20)', peaks: [0, 120, 210, 330, 470, 590, 720] },
            { y: 205, color: 'rgba(44, 62, 58, .16)', peaks: [0, 90, 250, 390, 520, 640, 720] }
        ];

        for (const layer of layers) {
            context.beginPath();
            context.moveTo(0, layer.y + 90);
            layer.peaks.forEach((x, index) => {
                const peakY = layer.y - (index % 2 === 0 ? 58 : 18);
                context.lineTo(x, peakY);
                context.lineTo(x + 55, layer.y + 55);
            });
            context.lineTo(720, layer.y + 110);
            context.lineTo(0, layer.y + 110);
            context.closePath();
            context.fillStyle = layer.color;
            context.fill();
        }

        context.strokeStyle = 'rgba(70, 70, 66, .28)';
        context.lineWidth = 3;
        context.lineCap = 'round';
        [[92, 92], [150, 72], [565, 82], [625, 62]].forEach(([x, y]) => {
            context.beginPath();
            context.moveTo(x - 18, y);
            context.quadraticCurveTo(x - 6, y - 9, x, y);
            context.quadraticCurveTo(x + 7, y - 9, x + 19, y);
            context.stroke();
        });

        context.restore();
    }

    function drawRoof(x, y, width) {
        context.save();
        context.fillStyle = '#263f3a';
        context.beginPath();
        context.moveTo(x - width / 2 - 18, y + 22);
        context.quadraticCurveTo(x - width / 4, y - 8, x, y - 14);
        context.quadraticCurveTo(x + width / 4, y - 8, x + width / 2 + 18, y + 22);
        context.quadraticCurveTo(x + width / 4, y + 8, x, y + 12);
        context.quadraticCurveTo(x - width / 4, y + 8, x - width / 2 - 18, y + 22);
        context.closePath();
        context.fill();

        context.strokeStyle = 'rgba(255, 235, 190, .35)';
        context.lineWidth = 2;
        for (let offset = -width / 2 + 18; offset < width / 2; offset += 24) {
            context.beginPath();
            context.moveTo(x + offset, y - 4);
            context.lineTo(x + offset + 8, y + 14);
            context.stroke();
        }
        context.restore();
    }

    function drawPaifang() {
        context.save();

        // Pillars
        [74, 646].forEach(x => {
            const pillarGradient = context.createLinearGradient(x - 16, 0, x + 16, 0);
            pillarGradient.addColorStop(0, '#5d1712');
            pillarGradient.addColorStop(.5, '#a52a21');
            pillarGradient.addColorStop(1, '#4c120e');
            context.fillStyle = pillarGradient;
            context.fillRect(x - 15, 58, 30, 112);
            context.fillStyle = '#d9a441';
            context.fillRect(x - 20, 104, 40, 10);
            context.fillRect(x - 20, 158, 40, 10);
        });

        // Beams and roofs
        context.fillStyle = '#6d1d16';
        context.fillRect(54, 72, 612, 22);
        context.fillRect(84, 122, 552, 16);
        drawRoof(360, 42, 560);
        drawRoof(360, 104, 430);

        // Central plaque
        roundedRect(218, 58, 284, 58, 8);
        context.fillStyle = '#2d1b12';
        context.fill();
        context.lineWidth = 4;
        context.strokeStyle = '#d9a441';
        context.stroke();

        context.textAlign = 'center';
        context.textBaseline = 'middle';
        context.font = '900 40px "Noto Serif TC", "PMingLiU", serif';
        context.fillStyle = '#f7d774';
        context.shadowColor = 'rgba(0,0,0,.45)';
        context.shadowBlur = 3;
        context.fillText('夜市彈珠', 360, 88);
        context.shadowBlur = 0;

        drawLantern(132, 128);
        drawLantern(588, 128);
        context.restore();
    }

    function drawLantern(x, y) {
        context.save();
        context.strokeStyle = '#5d1712';
        context.lineWidth = 2;
        context.beginPath();
        context.moveTo(x, y - 34);
        context.lineTo(x, y - 20);
        context.stroke();

        const gradient = context.createRadialGradient(x - 7, y - 8, 3, x, y, 30);
        gradient.addColorStop(0, '#fff2b2');
        gradient.addColorStop(.45, '#d64533');
        gradient.addColorStop(1, '#7f1d1d');
        context.fillStyle = gradient;
        context.beginPath();
        context.ellipse(x, y, 23, 29, 0, 0, Math.PI * 2);
        context.fill();
        context.strokeStyle = '#8c2b1d';
        context.stroke();

        context.fillStyle = '#ffe9a8';
        context.font = '900 22px "Noto Serif TC", serif';
        context.textAlign = 'center';
        context.textBaseline = 'middle';
        context.fillText('福', x, y + 1);
        context.restore();
    }

    function drawWoodBoard() {
        context.save();
        roundedRect(board.left, drawTop, board.right - board.left, board.bottom - drawTop, 24);
        context.clip();

        const plankWidth = 54;
        for (let x = board.left, index = 0; x < board.right; x += plankWidth, index++) {
            const gradient = context.createLinearGradient(x, drawTop, x + plankWidth, drawTop);
            gradient.addColorStop(0, index % 2 ? '#7a4a24' : '#8a572b');
            gradient.addColorStop(.5, index % 2 ? '#9a6535' : '#a9713d');
            gradient.addColorStop(1, index % 2 ? '#6d3f1f' : '#7a4a24');
            context.fillStyle = gradient;
            context.fillRect(x, drawTop, plankWidth, board.bottom - drawTop);

            context.strokeStyle = 'rgba(62, 35, 16, .55)';
            context.lineWidth = 2;
            context.beginPath();
            context.moveTo(x, drawTop);
            context.lineTo(x, board.bottom);
            context.stroke();

            context.strokeStyle = 'rgba(255, 220, 160, .13)';
            context.lineWidth = 1.4;
            for (let grain = 0; grain < 4; grain++) {
                const grainX = x + 10 + grain * 12;
                context.beginPath();
                context.moveTo(grainX, drawTop + 12);
                context.bezierCurveTo(
                    grainX - 5, drawTop + 220,
                    grainX + 6, drawTop + 470,
                    grainX - 3, board.bottom - 12);
                context.stroke();
            }
        }

        // Faded ink circle and character behind the pins.
        context.beginPath();
        context.arc(335, 455, 132, 0, Math.PI * 2);
        context.strokeStyle = 'rgba(43, 35, 28, .20)';
        context.lineWidth = 16;
        context.stroke();
        context.font = '900 92px "Noto Serif TC", "PMingLiU", serif';
        context.fillStyle = 'rgba(43, 35, 28, .16)';
        context.textAlign = 'center';
        context.textBaseline = 'middle';
        context.fillText('彈', 335, 458);

        context.restore();

        roundedRect(board.left, drawTop, board.right - board.left, board.bottom - drawTop, 24);
        context.lineWidth = 10;
        context.strokeStyle = '#3d2112';
        context.stroke();

        context.beginPath();
        context.moveTo(board.dividerX, board.dividerTop);
        context.lineTo(board.dividerX, board.bottom);
        context.lineWidth = 9;
        context.strokeStyle = '#4a2a16';
        context.stroke();
    }

    function drawPins() {
        for (const pin of pins) {
            const gradient = context.createRadialGradient(pin.x - 2, pin.y - 2, 1, pin.x, pin.y, 8);
            gradient.addColorStop(0, '#fff8d6');
            gradient.addColorStop(.45, pin.isBonus ? '#e4572e' : '#d9a441');
            gradient.addColorStop(1, pin.isBonus ? '#7f1d1d' : '#6d4c12');

            context.beginPath();
            context.arc(pin.x, pin.y, 7, 0, Math.PI * 2);
            context.fillStyle = gradient;
            context.fill();
            context.strokeStyle = 'rgba(45, 27, 18, .65)';
            context.lineWidth = 1;
            context.stroke();
        }
    }

    function drawSlots(slotCounts) {
        const slotWidth = (board.dividerX - board.left) / slots.length;
        const labelTop = board.slotTop - 52;

        slots.forEach((slot, index) => {
            const x = board.left + index * slotWidth;
            const isCenter = index === 3;

            // 分數牌移到格子上方，格內只留彈珠，直立四顆剛好填滿。
            const labelGradient = context.createLinearGradient(x, labelTop, x, board.slotTop);
            labelGradient.addColorStop(0, isCenter ? '#a52a21' : '#5d3a1a');
            labelGradient.addColorStop(1, isCenter ? '#6d1d16' : '#3d2112');
            context.fillStyle = labelGradient;
            context.fillRect(x + 3, labelTop, slotWidth - 6, board.slotTop - labelTop);
            context.strokeStyle = '#d9a441';
            context.lineWidth = 2;
            context.strokeRect(x + 7, labelTop + 5, slotWidth - 14, board.slotTop - labelTop - 10);

            context.textAlign = 'center';
            context.textBaseline = 'middle';
            context.fillStyle = '#ffe9a8';
            context.font = '900 21px "Noto Serif TC", "PMingLiU", serif';
            context.fillText(`${slot.label} ${slot.points}分`, x + slotWidth / 2, labelTop + 17);
            const count = slotCounts?.[index] ?? 0;
            context.font = '700 14px "Noto Serif TC", serif';
            context.fillStyle = count > 0 && count % 4 === 0 ? '#fff2b2' : 'rgba(255,233,168,.78)';
            context.fillText(`已進 ${count} 顆`, x + slotWidth / 2, labelTop + 38);

            const chamberGradient = context.createLinearGradient(x, board.slotTop, x, board.bottom);
            chamberGradient.addColorStop(0, 'rgba(45,27,18,.28)');
            chamberGradient.addColorStop(1, 'rgba(20,12,8,.48)');
            context.fillStyle = chamberGradient;
            context.fillRect(x + 3, board.slotTop, slotWidth - 6, board.bottom - board.slotTop);
        });

        context.strokeStyle = '#2d1b12';
        context.lineWidth = 7;
        for (let i = 1; i < slots.length; i++) {
            const x = board.left + i * slotWidth;
            context.beginPath();
            context.moveTo(x, board.slotTop);
            context.lineTo(x, board.bottom);
            context.stroke();
        }
    }

    function drawSupportBarAndTrough(supportBarOffset) {
        const offset = Math.max(0, Math.min(1, supportBarOffset ?? 0));

        // 底部球槽：未打的彈珠與回收後的彈珠都留在這裡。
        context.save();
        context.fillStyle = '#3d2112';
        roundedRect(34, 902, 626, 12, 6);
        context.fill();
        context.strokeStyle = '#d9a441';
        context.lineWidth = 2;
        context.stroke();
        context.fillStyle = '#5d3a1a';
        context.fillRect(40, 866, 10, 38);
        context.fillRect(620, 866, 10, 38);

        // 格子下方的橫桿。下一局時往右抽掉，格內彈珠落到球槽。
        const barX = board.left + offset * (board.dividerX - board.left);
        const barGradient = context.createLinearGradient(barX, 856, barX, 872);
        barGradient.addColorStop(0, '#d9a441');
        barGradient.addColorStop(.5, '#8a572b');
        barGradient.addColorStop(1, '#4a2a16');
        context.fillStyle = barGradient;
        roundedRect(barX, 856, board.dividerX - board.left, 14, 7);
        context.fill();
        context.strokeStyle = '#2d1b12';
        context.lineWidth = 2;
        context.stroke();

        // 橫桿把手
        context.beginPath();
        context.arc(barX + board.dividerX - board.left + 12, 863, 11, 0, Math.PI * 2);
        context.fillStyle = '#a52a21';
        context.fill();
        context.strokeStyle = '#d9a441';
        context.stroke();
        context.restore();
    }

    function drawPlunger(power) {
        const compression = power * .42;
        const top = 838 + compression;

        context.save();
        context.strokeStyle = '#3d2112';
        context.lineWidth = 5;
        context.beginPath();
        for (let i = 0; i <= 6; i++) {
            const y = top + i * 9;
            const x = 660 + (i % 2 === 0 ? -13 : 13);
            if (i === 0) context.moveTo(660, y);
            else context.lineTo(x, y);
        }
        context.stroke();

        context.fillStyle = '#a52a21';
        roundedRect(638, 892, 44, 18, 8);
        context.fill();
        context.strokeStyle = '#d9a441';
        context.lineWidth = 2;
        context.stroke();
        context.restore();
    }

    function drawBall(x, y) {
        context.save();
        context.beginPath();
        context.ellipse(x + 4, y + 16, 14, 5, 0, 0, Math.PI * 2);
        context.fillStyle = 'rgba(0,0,0,.30)';
        context.fill();

        const gradient = context.createRadialGradient(x - 5, y - 6, 2, x, y, 16);
        gradient.addColorStop(0, '#ffffff');
        gradient.addColorStop(.35, '#e8e3d5');
        gradient.addColorStop(.75, '#8d8577');
        gradient.addColorStop(1, '#3f3a33');
        context.beginPath();
        context.arc(x, y, 14, 0, Math.PI * 2);
        context.fillStyle = gradient;
        context.fill();
        context.strokeStyle = 'rgba(255,248,214,.8)';
        context.lineWidth = 1.5;
        context.stroke();
        context.restore();
    }

    function draw(state) {
        if (!context) return;

        context.clearRect(0, 0, 720, 920);
        drawBackground();
        drawWoodBoard();
        drawSlots(state.slotCounts);
        drawPins();
        drawSupportBarAndTrough(state.supportBarOffset);
        drawPlunger(state.power ?? 0);

        const balls = state.balls?.length
            ? state.balls
            : [{ x: state.ballX, y: state.ballY }];
        // 先畫格內與球槽的球，最後畫正在移動的球。
        balls
            .filter(ball => ball.state === 'Settled' || ball.state === 'Waiting')
            .forEach(ball => drawBall(ball.x, ball.y));
        balls
            .filter(ball => ball.state !== 'Settled' && ball.state !== 'Waiting')
            .forEach(ball => drawBall(ball.x, ball.y));
    }

    return { init, draw, loadLeaderboard, saveLeaderboard };
})();
