window.asulCanvas = {
    draw: (canvasId, districts) => {
        const canvas = document.getElementById(canvasId);
        if (!canvas) return;
        const context = canvas.getContext('2d');
        const width = canvas.width;
        const height = canvas.height;
        context.clearRect(0, 0, width, height);
        context.fillStyle = '#14232c';
        context.fillRect(0, 0, width, height);

        // Grid and public green corridors are illustrative, not a geographic map.
        context.strokeStyle = 'rgba(135, 180, 175, 0.10)';
        context.lineWidth = 1;
        for (let x = 30; x < width; x += 45) {
            context.beginPath(); context.moveTo(x, 0); context.lineTo(x, height); context.stroke();
        }
        for (let y = 25; y < height; y += 45) {
            context.beginPath(); context.moveTo(0, y); context.lineTo(width, y); context.stroke();
        }
        context.fillStyle = '#24443f';
        context.fillRect(0, height * 0.43, width, 36);
        context.fillRect(width * 0.32, 0, 32, height);
        context.fillStyle = '#77cdb1';
        context.font = '14px system-ui';
        context.fillText('CORREDOR VERDE', 18, height * 0.43 - 9);

        const colors = ['#58c9ab', '#66aee5', '#d99c62'];
        const count = Math.max(districts.length, 1);
        const cellWidth = width / count;
        districts.forEach((district, index) => {
            const centerX = cellWidth * index + cellWidth / 2;
            const centerY = height / 2 + 24;
            context.fillStyle = 'rgba(27, 49, 58, 0.95)';
            context.strokeStyle = colors[index % colors.length];
            context.lineWidth = 3;
            context.beginPath();
            context.roundRect(centerX - 112, centerY - 88, 224, 172, 18);
            context.fill(); context.stroke();

            context.fillStyle = '#edf7f4';
            context.font = '600 17px system-ui';
            context.textAlign = 'center';
            context.fillText(district.name, centerX, centerY - 35);
            context.fillStyle = colors[index % colors.length];
            context.font = '700 32px system-ui';
            context.fillText(String(district.population), centerX, centerY + 12);
            context.fillStyle = '#a8c1bd';
            context.font = '12px system-ui';
            context.fillText('HABITANTES', centerX, centerY + 38);

            for (let i = 0; i < Math.min(district.population, 20); i++) {
                const angle = (i / 20) * Math.PI * 2;
                const radiusX = 78 + (i % 3) * 5;
                const radiusY = 60 + (i % 4) * 3;
                context.fillStyle = colors[index % colors.length];
                context.beginPath();
                context.arc(centerX + Math.cos(angle) * radiusX, centerY + Math.sin(angle) * radiusY, 3, 0, Math.PI * 2);
                context.fill();
            }
        });
        context.textAlign = 'left';
    }
};
