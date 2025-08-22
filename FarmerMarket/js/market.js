let melogMarket = new Vue({
    el: '#app',
    data: {
        active: false,
        currentPage: 0,
        curs: 3,
        hays: 0,
        seedcount: 0,
        seedItems: [
            { id: 'WheatSeed', name: 'Семена пшеницы', price: 5 },
            { id: 'CucumberSeed', name: 'Семена огурца', price: 6 },
            { id: 'TomatoSeed', name: 'Семена помидора', price: 7 },
            { id: 'CabbageSeed', name: 'Семена капусты', price: 6 },
            { id: 'PotatoSeed', name: 'Семена картошки', price: 8 },
            { id: 'BlueberrySeed', name: 'Семена черники', price: 10 },
            { id: 'RaspberrySeed', name: 'Семена малины', price: 10 },
            { id: 'StrawberrySeed', name: 'Семена клубники', price: 10 },
            { id: 'MarijuanaSeed', name: 'Семена марихуаны', price: 50 }
        ],
        harvestItems: [
            'Wheat', 'Cucumber', 'Tomato', 'Cabbage', 'Potato',
            'Blueberry', 'Raspberry', 'Strawberry', 'Marijuana'
        ]
    },
    methods: {
        openMarket(data) {
            try {
                // Только курс, урожай, семена
                this.curs = data[0];
                this.hays = data[1];
                this.seedcount = data[2];

                this.active = true;
                this.currentPage = 0;

                mp.gui.cursor.show(true, true);
                mp.gui.chat.activate(false);
                mp.gui.chat.show(false);

                this.updateUI();
            } catch (e) {
                console.log("[Market] openMarket error:", e);
            }
        },
        closeMarket() {
            this.active = false;
            mp.gui.cursor.show(false, false);
            mp.gui.chat.activate(true);
            mp.gui.chat.show(true);
            mp.trigger("closeJobMenu");
        },
        buySeed(type, count = 1) {
            mp.trigger("farmerBuy", type, count);
            this.playSound('market/purchase.ogg');
        },
        sellHarvest(type, count = 1) {
            mp.trigger("farmerSell", type, count);
            this.playSound('market/coins.ogg');
        },
        changePage(page) {
            this.currentPage = page;
            mp.trigger("changePage", page);
            this.playSound('ui/click.ogg');
        },
        updateUI() {
            document.getElementById('curs').textContent = `$${this.curs}`;
            document.getElementById('hays').textContent = this.hays;
            document.getElementById('seedcount').textContent = this.seedcount;

            this.harvestItems.forEach(item => {
                const priceEl = document.getElementById(`price-${item.toLowerCase()}`);
                if (priceEl) priceEl.textContent = `$${this.curs}`;
            });
        },
        getIcon(itemId) {
            const icons = {
                'WheatSeed': 'package://images/items/inv-item-wheat-seed.png',
                'Wheat': 'package://images/items/inv-item-wheat.png',
                'CucumberSeed': 'package://images/items/inv-item-cucumber-seed.png',
                'Cucumber': 'package://images/items/inv-item-cucumber.png',
                'TomatoSeed': 'package://images/items/inv-item-tomato-seed.png',
                'Tomato': 'package://images/items/inv-item-tomato.png',
                'CabbageSeed': 'package://images/items/inv-item-cabbage-seed.png',
                'Cabbage': 'package://images/items/inv-item-cabbage.png',
                'PotatoSeed': 'package://images/items/inv-item-potato-seed.png',
                'Potato': 'package://images/items/inv-item-potato.png',
                'BlueberrySeed': 'package://images/items/inv-item-blueberry-seed.png',
                'Blueberry': 'package://images/items/inv-item-blueberry.png',
                'RaspberrySeed': 'package://images/items/inv-item-raspberry-seed.png',
                'Raspberry': 'package://images/items/inv-item-raspberry.png',
                'StrawberrySeed': 'package://images/items/inv-item-strawberry-seed.png',
                'Strawberry': 'package://images/items/inv-item-strawberry.png',
                'MarijuanaSeed': 'package://images/items/inv-item-marijuana-seed.png',
                'Marijuana': 'package://images/items/inv-item-marijuana.png'
            };
            return icons[itemId] || 'package://images/items/inv-item-unknown.png';
        },
        playSound(name) {
            try {
                const audio = new Audio(`package://sounds/${name}`);
                audio.volume = 0.4;
                audio.play().catch(() => {});
            } catch (e) {
                console.log("[SOUND] Ошибка:", name);
            }
        }
    }
});

// Глобальные функции
function openMarket(data) {
    if (typeof melogMarket !== 'undefined') {
        melogMarket.openMarket(data);
    }
}

// ✅ Принимает массив: [curs, hays, seedcount]
function setinfo(data) {
    if (typeof melogMarket !== 'undefined' && Array.isArray(data)) {
        melogMarket.curs = data[0];
        melogMarket.hays = data[1];
        melogMarket.seedcount = data[2];
        melogMarket.updateUI();
    }
}

function changePage(page) {
    if (typeof melogMarket !== 'undefined') {
        melogMarket.changePage(page);
    }
}