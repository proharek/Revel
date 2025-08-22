let melogFarmer = new Vue({
    el: '#app',
     {
        active: false,
        currentPage: 0,
        level: 1,
        exp: 0,
        seedcount: 0,
        onWork: false,
        maxlvl: 10,
        upgrades: {
            HasSprinkler: false,
            HasWheelbarrow: false,
            Fertilizer: 0,
            HasWorker: false
        },
        toolItems: [
            { type: 'wateringcan', name: 'Лейка', price: 800 },
            { type: 'pruningshears', name: 'Секатор', price: 1200 },
            { type: 'shovel', name: 'Лопата', price: 1500 }
        ],
        upgradeItems: [
            { type: 'wheelbarrow', name: 'Ящик для урожая', price: 3000 },
            { type: 'sprinkler', name: 'Автополив', price: 5000 },
            { type: 'fertilizer', name: 'Удобрение', price: 500 },
            { type: 'worker', name: 'Нанятый работник', price: 8000 }
        ]
    },
    methods: {
        openFarmerMenu(data) {
            try {
                [
                    this.level,
                    this.exp,
                    this.seedcount,
                    this.onWork,
                    this.maxlvl,
                    this.upgrades.HasSprinkler,
                    this.upgrades.HasWheelbarrow,
                    this.upgrades.Fertilizer,
                    this.upgrades.HasWorker
                ] = data;

                this.active = true;
                this.currentPage = 0;

                mp.gui.cursor.show(true, true);
                mp.gui.chat.activate(false);
                mp.gui.chat.show(false);
            } catch (e) {
                console.log("[Farmer] openFarmerMenu error:", e);
            }
        },
        closeFarmerMenu() {
            this.active = false;
            mp.gui.cursor.show(false, false);
            mp.gui.chat.activate(true);
            mp.gui.chat.show(true);
            mp.trigger("closeJobMenu");
        },
        startWork(state) {
            mp.trigger("changeWorkState", state);
            this.playSound('ui/click.ogg');
        },
        buyTool(type) {
            mp.trigger("buyFarmerTool", type);
            this.playSound('market/purchase.ogg');
        },
        buyUpgrade(type) {
            mp.trigger("buyFarmerUpgrade", type);
            this.playSound('market/purchase.ogg');
        },
        changePage(page) {
            this.currentPage = page;
            this.playSound('ui/click.ogg');
        },
        getIcon(itemId) {
            const icons = {
                'wateringcan': 'package://images/items/inv-item-watering-can.png',
                'pruningshears': 'package://images/items/inv-item-pruning-shears.png',
                'shovel': 'package://images/items/inv-item-shovel.png',
                'sprinkler': 'package://images/items/inv-item-sprinkler.png',
                'wheelbarrow': 'package://images/items/inv-item-wheelbarrow.png',
                'fertilizer': 'package://images/items/inv-item-fertilizer.png',
                'worker': 'package://images/items/inv-item-worker.png'
            };
            return icons[itemId] || 'package://images/items/inv-item-unknown.png';
        },
        isUpgradeDisabled(type) {
            if (type === 'fertilizer') return this.upgrades.Fertilizer >= 10;
            if (type === 'sprinkler') return this.upgrades.HasSprinkler;
            if (type === 'wheelbarrow') return this.upgrades.HasWheelbarrow;
            if (type === 'worker') return this.upgrades.HasWorker;
            return false;
        },
        getUpgradeButtonText(type) {
            if (type === 'fertilizer') return `Добавить за $500`;
            return this.isUpgradeDisabled(type) ? 'Куплено' : `Купить за $${this.getUpgradePrice(type)}`;
        },
        getUpgradePrice(type) {
            const prices = {
                sprinkler: 5000,
                wheelbarrow: 3000,
                fertilizer: 500,
                worker: 8000
            };
            return prices[type] || 0;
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
function openFarmerMenu(data) {
    if (typeof melogFarmer !== 'undefined') {
        melogFarmer.openFarmerMenu(data);
    }
}

function closeFarmerMenu() {
    if (typeof melogFarmer !== 'undefined') {
        melogFarmer.closeFarmerMenu();
    }
}