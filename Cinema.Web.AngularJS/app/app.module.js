(function () {
  'use strict';

  var app = angular.module('cinemaApp', ['ngRoute']);

  /* ========================================================================
     CONFIG SERVICE — API Base URL, Prefix (/api or /admin), ApiKey
     ======================================================================== */
  app.factory('ConfigService', function () {
    var STORAGE_KEY = 'cinema_api_config_v1';
    var defaults = {
      baseUrl: 'https://localhost:7210',
      prefix: '/api',
      apiKey: '123456'
    };

    var current = load();

    function load() {
      try {
        var raw = localStorage.getItem(STORAGE_KEY);
        if (!raw) return angular.copy(defaults);
        var parsed = JSON.parse(raw);
        return {
          baseUrl: (parsed.baseUrl || defaults.baseUrl).replace(/\/+$/, ''),
          prefix: parsed.prefix || defaults.prefix,
          apiKey: parsed.apiKey || defaults.apiKey
        };
      } catch (e) {
        return angular.copy(defaults);
      }
    }

    return {
      get: function () {
        return current;
      },
      save: function (next) {
        current.baseUrl = (next.baseUrl || defaults.baseUrl).trim().replace(/\/+$/, '');
        current.prefix = (next.prefix || defaults.prefix).trim();
        current.apiKey = (next.apiKey || defaults.apiKey).trim();
        localStorage.setItem(STORAGE_KEY, JSON.stringify(current));
        return current;
      },
      apiUrl: function (relativePath) {
        var clean = relativePath.charAt(0) === '/' ? relativePath : '/' + relativePath;
        return current.baseUrl + current.prefix + clean;
      },
      rootUrl: function (relativePath) {
        var clean = relativePath.charAt(0) === '/' ? relativePath : '/' + relativePath;
        return current.baseUrl + clean;
      }
    };
  });

  /* ========================================================================
     TOAST SERVICE — Lightweight Notification Stack
     ======================================================================== */
  app.factory('ToastService', ['$timeout', function ($timeout) {
    var list = [];
    var seq = 1;

    function push(type, title, message, durationMs) {
      var id = seq++;
      list.push({ id: id, type: type, title: title, message: message });
      $timeout(function () {
        dismiss(id);
      }, durationMs || 4500);
    }

    function dismiss(id) {
      for (var i = list.length - 1; i >= 0; i--) {
        if (list[i].id === id) {
          list.splice(i, 1);
          break;
        }
      }
    }

    return {
      items: list,
      success: function (msg, title) { push('success', title || 'Thành công', msg, 4200); },
      error: function (msg, title) { push('error', title || 'Có lỗi xảy ra', msg, 5600); },
      info: function (msg, title) { push('info', title || 'Thông báo', msg, 4200); },
      dismiss: dismiss
    };
  }]);

  /* ========================================================================
     ERROR MESSAGE HELPER — Handles JSON, Plain String, and Blob Errors
     ======================================================================== */
  app.factory('ErrorHelper', ['$q', function ($q) {
    function extractSync(err, fallback) {
      if (!err) return fallback || 'Không thể kết nối tới máy chủ API.';
      if (err.status === -1 || err.status === 0) {
        return 'Không thể kết nối tới Backend API. Hãy kiểm tra APICinema đã chạy (F5) và trình duyệt đã tin cậy HTTPS localhost.';
      }
      if (err.status === 401) {
        return typeof err.data === 'string' && err.data ? err.data : 'Phiên đăng nhập không hợp lệ hoặc thiếu ApiKey (401 Unauthorized).';
      }
      if (err.status === 403) {
        return 'Bạn không có quyền thực hiện thao tác này (403 Forbidden).';
      }
      if (typeof err.data === 'string' && err.data.trim()) {
        return err.data.replace(/^"|"$/g, '');
      }
      if (err.data && typeof err.data === 'object') {
        if (err.data.message) return err.data.message;
        if (err.data.Message) return err.data.Message;
        if (err.data.title) return err.data.title;
        if (err.data.thongBao) return err.data.thongBao;
        if (err.data.errors) {
          var firstKey = Object.keys(err.data.errors)[0];
          if (firstKey && err.data.errors[firstKey].length) {
            return err.data.errors[firstKey][0];
          }
        }
      }
      return fallback || ('Lỗi máy chủ (' + err.status + ').');
    }

    return {
      parse: function (err, fallback) {
        if (err && err.data instanceof Blob) {
          var deferred = $q.defer();
          var reader = new FileReader();
          reader.onload = function () {
            try {
              var parsed = JSON.parse(reader.result);
              deferred.resolve(parsed.message || parsed.Message || reader.result);
            } catch (e) {
              deferred.resolve(reader.result || extractSync({ status: err.status }, fallback));
            }
          };
          reader.onerror = function () {
            deferred.resolve(extractSync({ status: err.status }, fallback));
          };
          reader.readAsText(err.data);
          return deferred.promise;
        }
        return $q.when(extractSync(err, fallback));
      }
    };
  }]);

  /* ========================================================================
     HTTP INTERCEPTOR — Auto-inject ApiKey + JWT Bearer Token
     ======================================================================== */
  app.factory('ApiInterceptor', ['$q', 'ConfigService', function ($q, ConfigService) {
    return {
      request: function (config) {
        var cfg = ConfigService.get();
        var url = config.url || '';
        var isBackendCall = url.indexOf(cfg.baseUrl) === 0;

        if (isBackendCall) {
          config.headers = config.headers || {};
          var isHealth = /\/health(\?|$)/i.test(url);
          if (!isHealth && cfg.apiKey) {
            config.headers.ApiKey = cfg.apiKey;
          }
          var token = localStorage.getItem('cinema_jwt_token');
          if (token && !isHealth) {
            config.headers.Authorization = 'Bearer ' + token;
          }
        }
        return config;
      },
      responseError: function (rejection) {
        return $q.reject(rejection);
      }
    };
  }]);

  /* ========================================================================
     ROUTES + RBAC METADATA
     ======================================================================== */
  app.config(['$routeProvider', '$httpProvider', '$locationProvider',
    function ($routeProvider, $httpProvider, $locationProvider) {
      $locationProvider.hashPrefix('!');
      $httpProvider.interceptors.push('ApiInterceptor');

      $routeProvider
        .when('/', {
          templateUrl: 'app/views/home.html',
          controller: 'HomeController',
          controllerAs: 'vm'
        })
        .when('/booking/:showtimeId', {
          templateUrl: 'app/views/booking.html',
          controller: 'BookingController',
          controllerAs: 'vm'
        })
        .when('/tickets', {
          templateUrl: 'app/views/tickets.html',
          controller: 'TicketsController',
          controllerAs: 'vm',
          roles: ['Admin', 'Staff', 'Customer']
        })
        .when('/login', {
          templateUrl: 'app/views/login.html',
          controller: 'AuthController',
          controllerAs: 'vm'
        })
        .when('/register', {
          templateUrl: 'app/views/register.html',
          controller: 'AuthController',
          controllerAs: 'vm'
        })
        .when('/forgot-password', {
          templateUrl: 'app/views/forgot-password.html',
          controller: 'AuthController',
          controllerAs: 'vm'
        })
        .when('/staff/checkin', {
          templateUrl: 'app/views/staff-checkin.html',
          controller: 'StaffController',
          controllerAs: 'vm',
          roles: ['Admin', 'Manager', 'Staff']
        })
        .when('/admin/movies', {
          templateUrl: 'app/views/admin-movies.html',
          controller: 'AdminMoviesController',
          controllerAs: 'vm',
          roles: ['Admin', 'Manager']
        })
        .when('/admin/rooms', {
          templateUrl: 'app/views/admin-rooms.html',
          controller: 'AdminRoomsController',
          controllerAs: 'vm',
          roles: ['Admin', 'Manager']
        })
        .when('/admin/showtimes', {
          templateUrl: 'app/views/admin-showtimes.html',
          controller: 'AdminShowtimesController',
          controllerAs: 'vm',
          roles: ['Admin', 'Manager']
        })
        .when('/admin/reports', {
          templateUrl: 'app/views/admin-reports.html',
          controller: 'AdminReportsController',
          controllerAs: 'vm',
          roles: ['Admin', 'Manager']
        })
        .when('/admin/users', {
          templateUrl: 'app/views/admin-users.html',
          controller: 'AdminUsersController',
          controllerAs: 'vm',
          roles: ['Admin']
        })
        .otherwise({ redirectTo: '/' });
    }
  ]);

  /* ========================================================================
     ROUTE GUARD — Enforce Login & Role-Based Access
     ======================================================================== */
  app.run(['$rootScope', '$location', 'AuthService', 'ToastService',
    function ($rootScope, $location, AuthService, ToastService) {
      $rootScope.$on('$routeChangeStart', function (event, next) {
        if (!next || !next.roles || !next.roles.length) return;

        var user = AuthService.getCurrentUser();
        if (!user) {
          event.preventDefault();
          ToastService.info('Vui lòng đăng nhập để truy cập trang này.', 'Yêu cầu đăng nhập');
          $location.path('/login');
          return;
        }

        if (!AuthService.hasAnyRole(next.roles)) {
          event.preventDefault();
          ToastService.error(
            'Vai trò "' + user.role + '" không được phép truy cập khu vực này (yêu cầu: ' + next.roles.join(', ') + ').',
            '403 Không có quyền'
          );
          $location.path('/');
        }
      });
    }
  ]);

  /* ========================================================================
     CUSTOM FILTERS (VND Currency, Short Vietnamese Date/Time)
     ======================================================================== */
  app.filter('vnd', function () {
    return function (amount) {
      var n = Number(amount);
      if (isNaN(n)) return '0 ₫';
      return Math.round(n).toLocaleString('vi-VN') + ' ₫';
    };
  });

  app.filter('vnDateTime', function () {
    return function (iso) {
      if (!iso) return '—';
      var d = new Date(iso);
      if (isNaN(d.getTime())) return iso;
      var pad = function (v) { return v < 10 ? '0' + v : '' + v; };
      return pad(d.getDate()) + '/' + pad(d.getMonth() + 1) + '/' + d.getFullYear() + ' ' +
             pad(d.getHours()) + ':' + pad(d.getMinutes());
    };
  });

  app.filter('vnTime', function () {
    return function (iso) {
      if (!iso) return '—';
      var d = new Date(iso);
      if (isNaN(d.getTime())) return iso;
      var pad = function (v) { return v < 10 ? '0' + v : '' + v; };
      return pad(d.getHours()) + ':' + pad(d.getMinutes());
    };
  });

  app.filter('vnDate', function () {
    return function (iso) {
      if (!iso) return '—';
      var d = new Date(iso);
      if (isNaN(d.getTime())) return iso;
      var pad = function (v) { return v < 10 ? '0' + v : '' + v; };
      return pad(d.getDate()) + '/' + pad(d.getMonth() + 1) + '/' + d.getFullYear();
    };
  });

  app.directive('posterFallback', function () {
    return {
      restrict: 'A',
      link: function (scope, element, attrs) {
        element.on('error', function () {
          var fallback = attrs.posterFallback || 'assets/posters/poster-04-dune-2.jpg';
          if (element.attr('src') !== fallback) {
            element.attr('src', fallback);
          }
        });
      }
    };
  });
})();
