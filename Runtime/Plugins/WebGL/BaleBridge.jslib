var BaleBridge = {
  $BaleBridgeState: {
    target: "BaleManager",
    app: function () {
      var app = window.Bale && window.Bale.WebApp;
      return app && app.initData ? app : null;
    },
    text: function (value) {
      var text = value || "";
      var size = lengthBytesUTF8(text) + 1;
      var buffer = _malloc(size);
      stringToUTF8(text, buffer, size);
      return buffer;
    },
    send: function (method, value) {
      SendMessage(BaleBridgeState.target, method, value || "");
    }
  },

  BaleIsAvailable__deps: ["$BaleBridgeState"],
  BaleIsAvailable: function () {
    return BaleBridgeState.app() ? 1 : 0;
  },

  BaleGetInitData__deps: ["$BaleBridgeState"],
  BaleGetInitData: function () {
    var app = BaleBridgeState.app();
    return BaleBridgeState.text(app ? app.initData : "");
  },

  BaleGetUser__deps: ["$BaleBridgeState"],
  BaleGetUser: function () {
    var app = BaleBridgeState.app();
    var user = app && app.initDataUnsafe && app.initDataUnsafe.user;
    return BaleBridgeState.text(user ? JSON.stringify(user) : "");
  },

  BaleGetStartParam__deps: ["$BaleBridgeState"],
  BaleGetStartParam: function () {
    var app = BaleBridgeState.app();
    var param = app ? app.startParam || (app.initDataUnsafe && app.initDataUnsafe.start_param) : "";
    return BaleBridgeState.text(param);
  },

  BaleGetColorScheme__deps: ["$BaleBridgeState"],
  BaleGetColorScheme: function () {
    var app = BaleBridgeState.app();
    return BaleBridgeState.text(app ? app.colorScheme : "");
  },

  BaleStart__deps: ["$BaleBridgeState"],
  BaleStart: function (expand, confirmClosing, headerColor) {
    var app = BaleBridgeState.app();
    if (!app) {
      return;
    }
    var color = UTF8ToString(headerColor);
    app.ready();
    if (expand) {
      app.expand();
    }
    if (confirmClosing) {
      app.enableClosingConfirmation();
    }
    if (color) {
      app.setHeaderColor(color);
    }
    app.BackButton.onClick(function () {
      BaleBridgeState.send("OnBackPressed");
    });
  },

  BaleClose__deps: ["$BaleBridgeState"],
  BaleClose: function () {
    var app = BaleBridgeState.app();
    if (app) {
      app.close();
    }
  },

  BaleSetBackButton__deps: ["$BaleBridgeState"],
  BaleSetBackButton: function (visible) {
    var app = BaleBridgeState.app();
    if (!app) {
      return;
    }
    if (visible) {
      app.BackButton.show();
    } else {
      app.BackButton.hide();
    }
  },

  BaleHaptic__deps: ["$BaleBridgeState"],
  BaleHaptic: function (kind, style) {
    var app = BaleBridgeState.app();
    if (!app || !app.HapticFeedback) {
      return;
    }
    var name = UTF8ToString(style);
    if (kind === 0) {
      app.HapticFeedback.impactOccurred(name);
    } else if (kind === 1) {
      app.HapticFeedback.notificationOccurred(name);
    } else {
      app.HapticFeedback.selectionChanged();
    }
  },

  BaleOpenLink__deps: ["$BaleBridgeState"],
  BaleOpenLink: function (url) {
    var app = BaleBridgeState.app();
    var address = UTF8ToString(url);
    if (app) {
      app.openLink(address);
    } else {
      window.open(address, "_blank");
    }
  },

  BaleAddToHomeScreen__deps: ["$BaleBridgeState"],
  BaleAddToHomeScreen: function () {
    var app = BaleBridgeState.app();
    if (app) {
      app.addToHomeScreen();
    }
  },

  BaleAskReview__deps: ["$BaleBridgeState"],
  BaleAskReview: function (delaySeconds) {
    var app = BaleBridgeState.app();
    if (app && app.askReview) {
      app.askReview({ delay_seconds: delaySeconds });
    }
  },

  BaleShareText__deps: ["$BaleBridgeState"],
  BaleShareText: function (text) {
    var message = UTF8ToString(text);
    var copyByHand = function () {
      var area = document.createElement("textarea");
      area.value = message;
      area.style.position = "fixed";
      area.style.opacity = "0";
      document.body.appendChild(area);
      area.select();
      var copied = false;
      try {
        copied = document.execCommand("copy");
      } catch (error) {
        copied = false;
      }
      document.body.removeChild(area);
      BaleBridgeState.send("OnShared", copied ? "copied" : "failed");
    };
    var copy = function () {
      if (!navigator.clipboard) {
        copyByHand();
        return;
      }
      navigator.clipboard.writeText(message).then(function () {
        BaleBridgeState.send("OnShared", "copied");
      }, copyByHand);
    };
    if (!navigator.share) {
      copy();
      return;
    }
    navigator.share({ text: message }).then(function () {
      BaleBridgeState.send("OnShared", "shared");
    }, function (error) {
      if (error && error.name === "AbortError") {
        BaleBridgeState.send("OnShared", "cancelled");
      } else {
        copy();
      }
    });
  },

  BaleOpenInvoice__deps: ["$BaleBridgeState"],
  BaleOpenInvoice: function (invoice) {
    var app = BaleBridgeState.app();
    if (!app) {
      BaleBridgeState.send("OnInvoiceClosed", "failed");
      return;
    }
    try {
      app.openInvoice(UTF8ToString(invoice), function (result) {
        BaleBridgeState.send("OnInvoiceClosed", result && result.status ? result.status : String(result || "failed"));
      });
    } catch (error) {
      BaleBridgeState.send("OnInvoiceClosed", "failed");
    }
  },

  BaleTakePageError__deps: ["$BaleBridgeState"],
  BaleTakePageError: function () {
    var error = "";
    try {
      error = localStorage.getItem("bale-page-error") || "";
      localStorage.removeItem("bale-page-error");
    } catch (blocked) {
      error = "";
    }
    return BaleBridgeState.text(error);
  },

  BaleFlushFiles: function () {
    if (typeof FS !== "undefined" && FS.syncfs) {
      FS.syncfs(false, function () {});
    }
  }
};

autoAddDeps(BaleBridge, "$BaleBridgeState");
mergeInto(LibraryManager.library, BaleBridge);
