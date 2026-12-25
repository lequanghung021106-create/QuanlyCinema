(function () {
  'use strict';

  angular.module('cinemaApp').factory('AuthService', ['$http', 'ConfigService', function ($http, ConfigService) {
    var TOKEN_KEY = 'cinema_jwt_token';
    var cachedUser = decodeToken(localStorage.getItem(TOKEN_KEY));

    function decodeBase64Url(str) {
      var base64 = str.replace(/-/g, '+').replace(/_/g, '/');
      var padded = base64 + '==='.slice((base64.length + 3) % 4);
      var binary = atob(padded);
      try {
        return decodeURIComponent(binary.split('').map(function (c) {
          return '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2);
        }).join(''));
      } catch (e) {
        return binary;
      }
    }

    function decodeToken(token) {
      if (!token) return null;
      try {
        var parts = token.split('.');
        if (parts.length !== 3) return null;
        var payload = JSON.parse(decodeBase64Url(parts[1]));
        var nowSec = Math.floor(Date.now() / 1000);
        if (payload.exp && payload.exp < nowSec) {
          localStorage.removeItem(TOKEN_KEY);
          return null;
        }
        var userId = payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] || payload.sub || payload.nameid;
        var email = payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'] || payload.email || '';
        var role = payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] || payload.role || 'Customer';
        return {
          userId: Number(userId) || 0,
          email: email,
          role: role,
          exp: payload.exp ? new Date(payload.exp * 1000) : null
        };
      } catch (e) {
        return null;
      }
    }

    return {
      getToken: function () {
        return localStorage.getItem(TOKEN_KEY);
      },
      getCurrentUser: function () {
        var token = localStorage.getItem(TOKEN_KEY);
        if (!token) {
          cachedUser = null;
          return null;
        }
        if (!cachedUser) {
          cachedUser = decodeToken(token);
        }
        return cachedUser;
      },
      hasAnyRole: function (roles) {
        var user = this.getCurrentUser();
        if (!user) return false;
        return roles.indexOf(user.role) !== -1;
      },
      login: function (email, password) {
        return $http.post(ConfigService.apiUrl('/nguoidung/login'), {
          email: email,
          password: password
        }).then(function (res) {
          var token = res.data && (res.data.token || res.data.Token);
          if (!token) {
            throw new Error('Máy chủ không trả về JWT token.');
          }
          localStorage.setItem(TOKEN_KEY, token);
          cachedUser = decodeToken(token);
          return cachedUser;
        });
      },
      register: function (payload) {
        return $http.post(ConfigService.apiUrl('/nguoidung/register'), payload).then(function (res) {
          return res.data;
        });
      },
      forgotPassword: function (email) {
        return $http.post(ConfigService.apiUrl('/nguoidung/forgot-password'), { email: email }).then(function (res) {
          return res.data;
        });
      },
      resetPassword: function (token, newPassword) {
        return $http.post(ConfigService.apiUrl('/nguoidung/reset-password'), {
          token: token,
          newPassword: newPassword
        }).then(function (res) {
          return res.data;
        });
      },
      logout: function () {
        localStorage.removeItem(TOKEN_KEY);
        cachedUser = null;
      }
    };
  }]);
})();
