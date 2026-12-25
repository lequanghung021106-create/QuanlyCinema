(function () {
  'use strict';

  angular.module('cinemaApp').controller('AuthController', [
    '$location', 'AuthService', 'ToastService', 'ErrorHelper',
    function ($location, AuthService, ToastService, ErrorHelper) {
      var vm = this;

      vm.busy = false;
      vm.error = '';
      vm.successMsg = '';

      vm.loginForm = { email: '', password: '' };
      vm.registerForm = { fullName: '', email: '', password: '', phone: '' };
      vm.forgotForm = { email: '' };
      vm.resetForm = { token: '', newPassword: '' };
      vm.resetTokenInfo = null;

      vm.demoAccounts = [
        { role: 'Admin',    label: 'Admin (Toàn quyền)',   email: 'admin@cinema.com',   password: 'hash_admin' },
        { role: 'Manager',  label: 'Manager (Quản lý rạp)', email: 'manager@cinema.com', password: 'hash_manager' },
        { role: 'Staff',    label: 'Staff (Bán vé & QR)',  email: 'staff@cinema.com',   password: 'hash_staff' },
        { role: 'Customer', label: 'Customer (Khách hàng)', email: 'user1@gmail.com',    password: 'hash_123456' }
      ];

      vm.fillDemo = function (acc) {
        vm.loginForm.email = acc.email;
        vm.loginForm.password = acc.password;
        vm.error = '';
      };

      vm.submitLogin = function () {
        vm.busy = true;
        vm.error = '';
        AuthService.login(vm.loginForm.email.trim(), vm.loginForm.password).then(function (user) {
          vm.busy = false;
          ToastService.success('Chào mừng ' + user.email + ' (' + user.role + ')!', 'Đăng nhập thành công');
          if (user.role === 'Admin' || user.role === 'Manager') {
            $location.path('/admin/reports');
          } else if (user.role === 'Staff') {
            $location.path('/staff/checkin');
          } else {
            $location.path('/');
          }
        }, function (err) {
          vm.busy = false;
          ErrorHelper.parse(err, 'Sai email hoặc mật khẩu.').then(function (msg) {
            vm.error = msg;
          });
        });
      };

      vm.submitRegister = function () {
        vm.busy = true;
        vm.error = '';
        vm.successMsg = '';
        AuthService.register({
          fullName: vm.registerForm.fullName.trim(),
          email: vm.registerForm.email.trim(),
          password: vm.registerForm.password,
          phone: vm.registerForm.phone ? vm.registerForm.phone.trim() : null
        }).then(function (res) {
          vm.busy = false;
          vm.successMsg = (res && (res.message || res.Message)) || 'Đăng ký tài khoản thành công!';
          ToastService.success(vm.successMsg, 'Đăng ký thành công');
          vm.loginForm.email = vm.registerForm.email;
          $location.path('/login');
        }, function (err) {
          vm.busy = false;
          ErrorHelper.parse(err, 'Đăng ký thất bại (email có thể đã tồn tại).').then(function (msg) {
            vm.error = msg;
          });
        });
      };

      vm.submitForgot = function () {
        vm.busy = true;
        vm.error = '';
        vm.resetTokenInfo = null;
        AuthService.forgotPassword(vm.forgotForm.email.trim()).then(function (res) {
          vm.busy = false;
          vm.resetTokenInfo = res;
          vm.resetForm.token = (res && (res.token || res.Token)) || '';
          ToastService.success('Đã tạo mã đặt lại mật khẩu (hiệu lực 15 phút).', 'Tạo token thành công');
        }, function (err) {
          vm.busy = false;
          ErrorHelper.parse(err, 'Không tìm thấy email hợp lệ.').then(function (msg) {
            vm.error = msg;
          });
        });
      };

      vm.submitReset = function () {
        vm.busy = true;
        vm.error = '';
        vm.successMsg = '';
        AuthService.resetPassword(vm.resetForm.token.trim(), vm.resetForm.newPassword).then(function (res) {
          vm.busy = false;
          vm.successMsg = (res && (res.message || res.Message)) || 'Đặt lại mật khẩu thành công!';
          ToastService.success(vm.successMsg, 'Đã đổi mật khẩu');
          $location.path('/login');
        }, function (err) {
          vm.busy = false;
          ErrorHelper.parse(err, 'Token không hợp lệ hoặc đã hết hạn.').then(function (msg) {
            vm.error = msg;
          });
        });
      };
    }
  ]);
})();
