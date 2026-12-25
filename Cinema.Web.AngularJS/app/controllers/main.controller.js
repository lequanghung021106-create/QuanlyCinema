(function () {
  'use strict';

  angular.module('cinemaApp').controller('MainController', [
    '$location', 'AuthService', 'CinemaApiService', 'ConfigService', 'ToastService',
    function ($location, AuthService, CinemaApiService, ConfigService, ToastService) {
      var main = this;

      main.toasts = ToastService.items;
      main.apiConfig = ConfigService.get();
      main.showSettingsModal = false;
      main.settingsForm = angular.copy(main.apiConfig);
      main.health = { status: 'Checking', timestampUtc: null, checking: true };

      main.currentUser = function () {
        return AuthService.getCurrentUser();
      };

      main.hasAnyRole = function (roles) {
        return AuthService.hasAnyRole(roles);
      };

      main.userInitial = function () {
        var u = AuthService.getCurrentUser();
        return u && u.email ? u.email.charAt(0).toUpperCase() : '?';
      };

      main.isActive = function (prefix) {
        var p = $location.path() || '/';
        if (prefix === '/') return p === '/';
        return p.indexOf(prefix) === 0;
      };

      main.dismissToast = function (id) {
        ToastService.dismiss(id);
      };

      main.logout = function () {
        AuthService.logout();
        ToastService.info('Bạn đã đăng xuất khỏi hệ thống.', 'Đăng xuất');
        $location.path('/login');
      };

      main.checkHealth = function () {
        main.health.checking = true;
        CinemaApiService.getHealth().then(function (data) {
          main.health = {
            status: (data && data.status) || 'Healthy',
            timestampUtc: data && data.timestampUtc,
            checking: false
          };
        }, function () {
          main.health = { status: 'Offline', timestampUtc: null, checking: false };
        });
      };

      main.openSettings = function () {
        main.settingsForm = angular.copy(ConfigService.get());
        main.showSettingsModal = true;
        main.checkHealth();
      };

      main.closeSettings = function () {
        main.showSettingsModal = false;
      };

      main.closeSettingsOnBackdrop = function ($event) {
        if ($event.target === $event.currentTarget) {
          main.showSettingsModal = false;
        }
      };

      main.applyPreset = function (type) {
        if (type === 'core') {
          main.settingsForm = { baseUrl: 'https://localhost:7210', prefix: '/api', apiKey: '123456' };
        } else if (type === 'gateway') {
          main.settingsForm = { baseUrl: 'https://localhost:7157', prefix: '/admin', apiKey: '123456' };
        } else if (type === 'docker') {
          main.settingsForm = { baseUrl: 'http://localhost:8080', prefix: '/api', apiKey: '123456' };
        }
      };

      main.saveSettings = function () {
        ConfigService.save(main.settingsForm);
        main.apiConfig = ConfigService.get();
        main.checkHealth();
        ToastService.success('Đã cập nhật cấu hình kết nối: ' + main.apiConfig.baseUrl + main.apiConfig.prefix);
        main.showSettingsModal = false;
      };

      main.checkHealth();
    }
  ]);
})();
