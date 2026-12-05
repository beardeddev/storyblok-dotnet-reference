const navigation = document.querySelector("[data-site-navigation]");
const toggle = navigation?.querySelector(".navbar-burger");
const menu = navigation?.querySelector(".navbar-menu");

if (toggle && menu) {
    const desktop = window.matchMedia("(min-width: 720px)");
    const disclosures = Array.from(menu.querySelectorAll("details"));

    function closeDisclosure(disclosure) {
        disclosure.open = false;
        for (const child of disclosure.querySelectorAll("details[open]")) {
            child.open = false;
        }
    }

    function setMenuOpen(open) {
        toggle.setAttribute("aria-expanded", String(open));
        toggle.classList.toggle("is-active", open);
        menu.classList.toggle("is-active", open);

        if (!open) {
            disclosures.forEach(closeDisclosure);
        }
    }

    function positionSubmenu(disclosure) {
        const submenu = disclosure.querySelector(":scope > ul");
        submenu.classList.remove("opens-left");
        submenu.style.removeProperty("--submenu-shift");

        if (!desktop.matches || !submenu.getClientRects().length) {
            return;
        }

        const viewportWidth = document.documentElement.clientWidth;
        const gutter = 8;
        let bounds = submenu.getBoundingClientRect();

        if (disclosure.closest(".site-navigation-submenu") && bounds.right > viewportWidth - gutter) {
            submenu.classList.add("opens-left");
            bounds = submenu.getBoundingClientRect();
        }

        const shift = Math.max(gutter, Math.min(bounds.left, viewportWidth - gutter - bounds.width)) - bounds.left;
        submenu.style.setProperty("--submenu-shift", `${shift}px`);
    }

    navigation.classList.add("is-enhanced");
    toggle.hidden = false;

    toggle.addEventListener("click", () => {
        setMenuOpen(toggle.getAttribute("aria-expanded") !== "true");
    });

    for (const disclosure of disclosures) {
        disclosure.addEventListener("toggle", () => {
            if (!disclosure.open) {
                closeDisclosure(disclosure);
                return;
            }

            const siblings = disclosure.parentElement.parentElement;
            for (const other of siblings.querySelectorAll(":scope > li > details[open]")) {
                if (other !== disclosure) {
                    closeDisclosure(other);
                }
            }

            positionSubmenu(disclosure);
        });
    }

    window.addEventListener("resize", () => {
        disclosures.filter(disclosure => disclosure.open).forEach(positionSubmenu);
    });

    navigation.addEventListener("keydown", (event) => {
        if (event.key !== "Escape") {
            return;
        }

        const item = event.target.closest(".site-navigation-item");
        const disclosure = item?.querySelector(":scope > details[open]") ?? event.target.closest("details[open]");

        if (disclosure) {
            closeDisclosure(disclosure);
            disclosure.querySelector(":scope > summary").focus();
        } else if (!desktop.matches && toggle.getAttribute("aria-expanded") === "true") {
            setMenuOpen(false);
            toggle.focus();
        } else {
            return;
        }

        event.preventDefault();
    });

    document.addEventListener("click", (event) => {
        if (!menu.contains(event.target) && !toggle.contains(event.target)) {
            setMenuOpen(false);
        }
    });
}
